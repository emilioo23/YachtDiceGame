namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// What the chat needs from the rooms: who is inside and the infractions of each player.
    /// </summary>
    public interface IRoomChatRules : IRoomQueries
    {
        /// <summary>
        /// Counts one more chat message with offensive words written by a player of a room.
        /// </summary>
        /// <param name="member">Room and identifier of the player who wrote the message.</param>
        /// <returns>
        /// The infractions of the player in the room, or zero if the room or the player do not exist.
        /// </returns>
        int RegisterChatInfraction(RoomMember member);
    }
}
