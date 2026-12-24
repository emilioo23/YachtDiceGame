using System;
using System.Collections.Generic;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Removes the absent players who will not return and the rooms that waited too long.
    /// </summary>
    public interface IRoomCleanup
    {
        /// <summary>
        /// Forgets a player who left a game in progress and did not come back in time, so the player cannot
        /// return to that game.
        /// </summary>
        /// <param name="member">Room and identifier of the absent player.</param>
        /// <returns>Whether the room exists and its state.</returns>
        RoomResult ForgetAbsentPlayer(RoomMember member);

        /// <summary>
        /// Forgets every absent player of a room whose game was annulled, so nobody waits to return to it and the
        /// room is deleted when no person is left inside.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>Whether the room exists and its state.</returns>
        RoomResult ForgetAbsentPlayers(string roomCode);

        /// <summary>
        /// Closes the rooms that waited fifteen minutes or more without starting their game.
        /// </summary>
        /// <param name="now">Current moment, in UTC.</param>
        /// <returns>The rooms that were closed, with the players who were inside, or an empty list.</returns>
        List<RoomDetails> CloseExpiredRooms(DateTime now);
    }
}
