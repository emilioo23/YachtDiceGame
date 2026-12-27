using System.Collections.Generic;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Starts and ends the games of the rooms.
    /// </summary>
    public interface IGameLifecycle
    {
        /// <summary>
        /// Starts the game of a room. If the room already had a game, the new one replaces it.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="participants">Players of the game, in the order of the turns.</param>
        /// <param name="speed">Speed chosen for the game, which sets the time of each turn.</param>
        /// <returns>The state of the new game.</returns>
        GameSnapshot Start(string roomCode, IEnumerable<GameParticipant> participants, GameSpeed speed);

        /// <summary>
        /// Puts back a game that was saved before the server stopped. Every player starts absent.
        /// </summary>
        /// <param name="savedGame">Saved game, with the identifiers that the room gave to the players.</param>
        /// <returns>The state of the restored game.</returns>
        /// <exception cref="System.ArgumentNullException">The saved game is null.</exception>
        GameSnapshot Restore(GameSnapshot savedGame);

        /// <summary>
        /// Cancels the game of a room because a player lost the connection and did not come back in time, and
        /// nobody else is connected. Nobody wins. If the game already ended, it stays as it was.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        GameActionResult Annul(string roomCode);

        /// <summary>
        /// Deletes the game of a room, for example because the room was closed.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        void End(string roomCode);
    }
}
