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
        private readonly LogicModeration.IChatRules _chatRules;
        private readonly CallbackRegistry<Contracts.IChatCallback> _callbacks;
        private readonly LogicLogging.AppLogger _logger;

        /// <summary>
        /// Initializes a new instance of the ChatService class.
        /// </summary>
        /// <param name="chatRules">Decides who can write, how a message is cleaned and when the host is warned.</param>
        /// <param name="channelState">Tells whether the client of each player is still connected.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public ChatService(
            LogicModeration.IChatRules chatRules,
            IChannelState<Contracts.IChatCallback> channelState,
            SessionAccess access)
            : base(access)
        {
            if (channelState == null)
            {
                throw new ArgumentNullException(nameof(channelState), LogMessages.ChatNullDependencyMessage);
            }

            _chatRules = chatRules
                ?? throw new ArgumentNullException(nameof(chatRules), LogMessages.ChatNullDependencyMessage);
            _callbacks = new CallbackRegistry<Contracts.IChatCallback>(channelState);
            _logger = new LogicLogging.AppLogger(GetType());
        }

        /// <summary>
        /// Subscribes the player to the messages of the room. The player must already be inside the room.
        /// </summary>
        /// <param name="member">Room and identifier of the player who joins the chat.</param>
        public void JoinChat(RoomContracts.RoomMember member)
        {
            Execute(member, () => SubscribeMember(Mapping.RoomMapper.ToLogic(member)));
        }

        /// <summary>
        /// Sends a chat message to every player subscribed to the room, including the sender. The author is
        /// the player that has the identifier, so a player cannot write in the name of another one.
        /// </summary>
        /// <param name="author">Room and identifier of the player who writes the message.</param>
        /// <param name="content">Text of the message.</param>
        public void SendChatMessage(RoomContracts.RoomMember author, string content)
        {
            Execute(author, () => DeliverMessage(Mapping.RoomMapper.ToLogic(author), content));
        }

        /// <summary>
        /// Stops sending the messages of the room to the player.
        /// </summary>
        /// <param name="member">Room and identifier of the player who leaves the chat.</param>
        public void LeaveChat(RoomContracts.RoomMember member)
        {
            Execute(member, () => UnsubscribeMember(Mapping.RoomMapper.ToLogic(member)));
        }

        private void DeliverMessage(LogicRooms.RoomMember member, string content)
        {
            bool hasContent = !string.IsNullOrWhiteSpace(content);

            if (hasContent && _chatRules.TryGetWriter(member, out LogicRooms.RoomPlayer writer))
            {
                string cleanContent = _chatRules.CleanMessage(content);
                Contracts.ChatMessage delivered = Mapping.ChatMapper.ToContract(writer, cleanContent);

                _callbacks.Notify(member.RoomCode, callback => callback.MessageReceived(delivered));

                if (_chatRules.RegisterInfraction(member, content))
                {
                    WarnHost(member, writer);
                }
            }
            else
            {
                _logger.Warning(LogMessages.IgnoredMessageLogMessage);
            }
        }

        private void UnsubscribeMember(LogicRooms.RoomMember member)
        {
            bool hasPlayer = !string.IsNullOrWhiteSpace(member.PlayerId);

            if (hasPlayer && !string.IsNullOrWhiteSpace(member.RoomCode))
            {
                _callbacks.Remove(member);
            }
        }

        private void WarnHost(LogicRooms.RoomMember member, LogicRooms.RoomPlayer offender)
        {
            if (_chatRules.TryGetHostToWarn(member, out LogicRooms.RoomPlayer host))
            {
                Contracts.ChatMessage notice = Mapping.ChatMapper.ToInfractionNotice(offender);

                _callbacks.NotifyPlayer(
                    new LogicRooms.RoomMember(member.RoomCode, host.Id),
                    callback => callback.MessageReceived(notice));
            }
        }

        private void SubscribeMember(LogicRooms.RoomMember member)
        {
            if (_chatRules.TryGetWriter(member, out _))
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
