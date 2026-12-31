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

        /// <summary>
        /// Finds the player who wants to use the chat. Only the players who are inside the room can use it.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="writer">Player found, or null if the player is not inside the room.</param>
        /// <returns>True if the player is inside the room.</returns>
        public bool TryGetWriter(RoomMember member, out RoomPlayer writer)
        {
            return _rooms.TryGetPlayer(member, out writer);
        }

        /// <summary>
        /// Prepares a message for the other players: it removes the repeated spaces, cuts the text that is too
        /// long and hides the offensive words and the links.
        /// </summary>
        /// <param name="content">Text written by the player.</param>
        /// <returns>The text that the room receives.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        public string CleanMessage(string content)
        {
            string collapsedContent = TextSpacing.Collapse(content);

            if (collapsedContent.Length > MaxMessageLength)
            {
                collapsedContent = collapsedContent.Substring(FirstCharacterIndex, MaxMessageLength);
            }

            return ChatCensor.Censor(_messageCensor.Censor(collapsedContent));
        }

        /// <summary>
        /// Counts an infraction of the player if the message has offensive words.
        /// </summary>
        /// <param name="author">Room and identifier of the player who wrote the message.</param>
        /// <param name="content">Text as the player wrote it.</param>
        /// <returns>True if the player reached the infractions that the host has to know about.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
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

        /// <summary>
        /// Finds the host who receives the warning about a player. A host is not warned about their own messages.
        /// </summary>
        /// <param name="offender">Room and identifier of the player with the infractions.</param>
        /// <param name="host">Host to warn, or null if there is nobody to warn.</param>
        /// <returns>True if there is a host to warn.</returns>
        public bool TryGetHostToWarn(RoomMember offender, out RoomPlayer host)
        {
            return _rooms.TryGetHost(offender.RoomCode, out host) && host.Id != offender.PlayerId;
        }
    }
}