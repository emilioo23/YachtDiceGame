using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Callbacks;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Chat
{
    using Contracts = YachtDice.Server.Contracts.Chat;
    using LogicLogging = YachtDice.Server.Logic.Logging;
    using LogicModeration = YachtDice.Server.Logic.Moderation;
    using LogicRooms = YachtDice.Server.Logic.Rooms;
    using RoomContracts = YachtDice.Server.Contracts.Rooms;

    /// <summary>
    /// Delivers the chat messages to every player subscribed to a room. Only the players who are inside the
    /// room can write in its chat.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Reentrant)]
    public class ChatService : ServiceBase, Contracts.IChatService
    {
        private const int MaxMessageLength = 200;
        private const int InfractionsToWarnHost = 3;
        private const int FirstCharacterIndex = 0;

        private readonly LogicRooms.IRoomChatRules _roomRules;
        private readonly LogicModeration.IMessageCensor _messageCensor;

        private readonly CallbackRegistry<Contracts.IChatCallback> _callbacks =
            new CallbackRegistry<Contracts.IChatCallback>(new WcfChannelState<Contracts.IChatCallback>());

        private readonly LogicLogging.AppLogger _logger;

        /// <summary>
        /// Initializes a new instance of the ChatService class.
        /// </summary>
        /// <param name="roomRules">The rules and the state of the rooms. It is shared with the room service.</param>
        /// <param name="messageCensor">Hides the offensive words of the messages.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        public ChatService(
            LogicRooms.IRoomChatRules roomRules,
            LogicModeration.IMessageCensor messageCensor,
            SessionAccess access)
            : base(access)
        {
            _roomRules = roomRules
                ?? throw new ArgumentNullException(nameof(roomRules), LogMessages.ChatNullDependencyMessage);
            _messageCensor = messageCensor ?? throw new ArgumentNullException(nameof(messageCensor),
                LogMessages.NullWordFilterMessage);
            _logger = new LogicLogging.AppLogger(GetType());
        }

        /// <summary>
        /// Subscribes the player to the messages of the room. The player must already be inside the room.
        /// </summary>
        /// <param name="member">Room and identifier of the player who joins the chat.</param>
        public void JoinChat(RoomContracts.RoomMember member)
        {
            LogicRooms.RoomMember joining = Mapping.RoomMapper.ToLogic(member);

            Execute(member, () => ProcessJoin(joining));
        }

        /// <summary>
        /// Sends a chat message to every player subscribed to the room, including the sender. The author is
        /// the player that has the identifier, so a player cannot write in the name of another one.
        /// </summary>
        /// <param name="author">Room and identifier of the player who writes the message.</param>
        /// <param name="content">Text of the message.</param>
        public void SendChatMessage(RoomContracts.RoomMember author, string content)
        {
            LogicRooms.RoomMember member = Mapping.RoomMapper.ToLogic(author);
            bool hasContent = !string.IsNullOrWhiteSpace(content);

            if (hasContent && _roomRules.TryGetPlayer(member, out LogicRooms.RoomPlayer writer))
            {
                Contracts.ChatMessage delivered = CreateDeliveredMessage(writer, content);

                _callbacks.Notify(member.RoomCode, callback => callback.MessageReceived(delivered));
                RegisterInfraction(member, writer, content);
            }
            else
            {
                _logger.Warning(LogMessages.IgnoredMessageLogMessage);
            }
        }

        /// <summary>
        /// Stops sending the messages of the room to the player.
        /// </summary>
        /// <param name="member">Room and identifier of the player who leaves the chat.</param>
        public void LeaveChat(RoomContracts.RoomMember member)
        {
            LogicRooms.RoomMember leaving = Mapping.RoomMapper.ToLogic(member);
            bool hasPlayer = !string.IsNullOrWhiteSpace(leaving.PlayerId);

            if (hasPlayer && !string.IsNullOrWhiteSpace(leaving.RoomCode))
            {
                _callbacks.Remove(leaving);
            }
        }

        private void RegisterInfraction(LogicRooms.RoomMember member, LogicRooms.RoomPlayer writer, string content)
        {
            bool hasOffensiveWord = _messageCensor.Censor(content) != content;

            if (hasOffensiveWord)
            {
                int infractions = _roomRules.RegisterChatInfraction(member);

                if (infractions == InfractionsToWarnHost)
                {
                    WarnHost(member.RoomCode, writer);
                }
            }
        }

        private void WarnHost(string roomCode, LogicRooms.RoomPlayer offender)
        {
            bool hasHost = _roomRules.TryGetHost(roomCode, out LogicRooms.RoomPlayer host);

            if (hasHost && host.Id != offender.Id)
            {
                var notice = new Contracts.ChatMessage
                {
                    AuthorId = offender.Id,
                    Author = offender.DisplayName,
                    Content = string.Empty,
                    IsInfractionNotice = true,
                    Timestamp = DateTime.UtcNow
                };

                _callbacks.NotifyPlayer(
                    new LogicRooms.RoomMember(roomCode, host.Id),
                    callback => callback.MessageReceived(notice));
            }
        }

        private Contracts.ChatMessage CreateDeliveredMessage(LogicRooms.RoomPlayer author, string content)
        {
            string collapsedContent = LogicModeration.TextSpacing.Collapse(content);

            if (collapsedContent.Length > MaxMessageLength)
            {
                collapsedContent = collapsedContent.Substring(FirstCharacterIndex, MaxMessageLength);
            }

            var deliveredMessage = new Contracts.ChatMessage
            {
                AuthorId = author.Id,
                Author = author.DisplayName,
                AvatarId = author.AvatarId,
                AuthorLevel = author.Level,
                Content = LogicModeration.ChatCensor.Censor(_messageCensor.Censor(collapsedContent)),
                Timestamp = DateTime.UtcNow
            };

            return deliveredMessage;
        }

        private void ProcessJoin(LogicRooms.RoomMember member)
        {
            if (_roomRules.TryGetPlayer(member, out _))
            {
                Contracts.IChatCallback callback =
                    OperationContext.Current.GetCallbackChannel<Contracts.IChatCallback>();
                ICommunicationObject channel = OperationContext.Current.Channel;

                _callbacks.Register(member, callback);
                channel.Closed += (sender, e) => HandleChannelEnded(member, callback);
                channel.Faulted += (sender, e) => HandleChannelEnded(member, callback);
            }
            else
            {
                throw new ArgumentException(LogMessages.NotInsideRoomMessage, nameof(member));
            }
        }

        private void HandleChannelEnded(LogicRooms.RoomMember member, Contracts.IChatCallback callback)
        {
            _callbacks.RemoveIfCurrent(member, callback);
        }
    }
}
