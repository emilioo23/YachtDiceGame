using System;

namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.Chat;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Creates the chat messages that are sent to the clients.
    /// </summary>
    internal static class ChatMapper
    {
        /// <summary>
        /// Creates the data contract of a message.
        /// </summary>
        /// <param name="author">Player who wrote the message.</param>
        /// <param name="content">Text of the message, already clean.</param>
        /// <returns>The message for the client.</returns>
        public static Contracts.ChatMessage ToContract(LogicRooms.RoomPlayer author, string content)
        {
            var chatMessage = new Contracts.ChatMessage
            {
                AuthorId = author.Id,
                Author = author.DisplayName,
                AvatarId = author.AvatarId,
                AuthorLevel = author.Level,
                Content = content,
                Timestamp = DateTime.UtcNow
            };

            return chatMessage;
        }

        /// <summary>
        /// Creates the notice that tells the host that a player wrote several messages with offensive words.
        /// </summary>
        /// <param name="offender">Player who wrote the messages.</param>
        /// <returns>The notice for the client of the host.</returns>
        public static Contracts.ChatMessage ToInfractionNotice(LogicRooms.RoomPlayer offender)
        {
            var infractionNotice = new Contracts.ChatMessage
            {
                AuthorId = offender.Id,
                Author = offender.DisplayName,
                Content = string.Empty,
                IsInfractionNotice = true,
                Timestamp = DateTime.UtcNow
            };

            return infractionNotice;
        }
    }
}