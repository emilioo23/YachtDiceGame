using System.Collections.Generic;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Finds the rooms that a player can enter and the ones where the player still has a place.
    /// </summary>
    public interface IRoomSearch
    {
        /// <summary>
        /// Gets the rooms that wait for players, public and private, ordered by the name of their host.
        /// </summary>
        /// <returns>A short description of each room whose game did not start.</returns>
        List<RoomSummary> GetOpenRooms();

        /// <summary>
        /// Looks for a game in progress that the player left and can still join again.
        /// </summary>
        /// <param name="playerName">Name that the player shows.</param>
        /// <returns>The code of the room, or an empty string if the player has no pending game.</returns>
        /// <exception cref="System.ArgumentException">The name is empty.</exception>
        string FindPendingRoomCode(string playerName);

        /// <summary>
        /// Finds the seats that a person still has in rooms that did not start, such as the seat of a session that
        /// lost the connection before the server noticed it.
        /// </summary>
        /// <param name="playerName">Name that the player shows.</param>
        /// <returns>The room and the identifier of each seat.</returns>
        /// <exception cref="System.ArgumentException">The name is empty.</exception>
        List<RoomMember> FindWaitingSeats(string playerName);

        /// <summary>
        /// Finds the seats that a person has in games in progress, as a player who is connected.
        /// </summary>
        /// <param name="playerName">Name that the player shows.</param>
        /// <returns>The room and the identifier of each seat.</returns>
        /// <exception cref="System.ArgumentException">The name is empty.</exception>
        List<RoomMember> FindGameSeats(string playerName);
    }
}
