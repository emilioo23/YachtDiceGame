namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Ways in which a player leaves a room.
    /// </summary>
    public interface IRoomExit
    {
        /// <summary>
        /// Takes the player out of the room. If the player was the host, the next player becomes the host. If
        /// the game already started, the player stays as an absent player and can come back. If nobody stays
        /// inside, the room is deleted.
        /// </summary>
        /// <param name="member">Room and identifier of the player who leaves.</param>
        /// <returns>Whether the player was inside and the state of the room after leaving.</returns>
        RoomResult Leave(RoomMember member);

        /// <summary>
        /// Takes out a player whose connection broke. It works like <see cref="Leave"/>, but a game in progress
        /// is kept while a person is absent, even if only computer players are inside, so the player can come
        /// back before the waiting time ends.
        /// </summary>
        /// <param name="member">Room and identifier of the player whose connection broke.</param>
        /// <returns>Whether the player was inside and the state of the room after the loss.</returns>
        RoomResult Disconnect(RoomMember member);
    }
}
