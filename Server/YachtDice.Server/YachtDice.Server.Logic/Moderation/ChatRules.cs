using System;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Moderation
{
    /// <summary>
    /// Applies the rules of the chat with the state of the rooms and the filter of offensive words.
    /// </summary>
    public sealed class ChatRules : IChatRules
    {
        private const int MaxMessageLength = 200;
        private const int InfractionsToWarnHost = 3;
        private const int FirstCharacterIndex = 0;

        private readonly IRoomChatRules _rooms;
        private readonly IMessageCensor _messageCensor;

        /// <summary>
        /// Initializes the rules with the rooms and the filter that they need.
        /// </summary>
        /// <param name="rooms">State of the rooms. It is shared with the services of the rooms.</param>
        /// <param name="messageCensor">Hides the offensive words of the messages.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public ChatRules(IRoomChatRules rooms, IMessageCensor messageCensor)
        {
            _rooms = rooms
                ?? throw new ArgumentNullException(nameof(rooms), LogMessages.ChatRulesNullDependencyMessage);
            _messageCensor = messageCensor
                ?? throw new ArgumentNullException(nameof(messageCensor), LogMessages.ChatRulesNullDependencyMessage);
        }

        /// <inheritdoc />
        public bool TryGetWriter(RoomMember member, out RoomPlayer writer)
        {
            return _rooms.TryGetPlayer(member, out writer);
        }

        /// <inheritdoc />
        public string CleanMessage(string content)
        {
            string collapsedContent = TextSpacing.Collapse(content);

            if (collapsedContent.Length > MaxMessageLength)
            {
                collapsedContent = collapsedContent.Substring(FirstCharacterIndex, MaxMessageLength);
            }

            return ChatCensor.Censor(_messageCensor.Censor(collapsedContent));
        }

        /// <inheritdoc />
        public bool RegisterInfraction(RoomMember author, string content)
        {
            var isWarningDue = false;
            bool hasOffensiveWord = _messageCensor.Censor(content) != content;

            if (hasOffensiveWord)
            {
                isWarningDue = _rooms.RegisterChatInfraction(author) == InfractionsToWarnHost;
            }

            return isWarningDue;
        }

        /// <inheritdoc />
        public bool TryGetHostToWarn(RoomMember offender, out RoomPlayer host)
        {
            return _rooms.TryGetHost(offender.RoomCode, out host) && host.Id != offender.PlayerId;
        }
    }
}