using System;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Moderation
{
    /// <summary>
    /// Rules of the chat of a room: who can write, how a message is cleaned and when the host is warned.
    /// </summary>
    public interface IChatRules
    {
        /// <summary>
        /// Finds the player who wants to use the chat. Only the players who are inside the room can use it.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="writer">Player found, or null if the player is not inside the room.</param>
        /// <returns>True if the player is inside the room.</returns>
        bool TryGetWriter(RoomMember member, out RoomPlayer writer);

        /// <summary>
        /// Prepares a message for the other players: it removes the repeated spaces, cuts the text that is too
        /// long and hides the offensive words and the links.
        /// </summary>
        /// <param name="content">Text written by the player.</param>
        /// <returns>The text that the room receives.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        string CleanMessage(string content);

        /// <summary>
        /// Counts an infraction of the player if the message has offensive words.
        /// </summary>
        /// <param name="author">Room and identifier of the player who wrote the message.</param>
        /// <param name="content">Text as the player wrote it.</param>
        /// <returns>True if the player reached the infractions that the host has to know about.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        bool RegisterInfraction(RoomMember author, string content);

        /// <summary>
        /// Finds the host who receives the warning about a player. A host is not warned about their own messages.
        /// </summary>
        /// <param name="offender">Room and identifier of the player with the infractions.</param>
        /// <param name="host">Host to warn, or null if there is nobody to warn.</param>
        /// <returns>True if there is a host to warn.</returns>
        bool TryGetHostToWarn(RoomMember offender, out RoomPlayer host);
    }
}