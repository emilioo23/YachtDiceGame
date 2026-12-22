namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Removes the saved games that stayed in the database because it failed when they finished.
    /// </summary>
    public interface IGameCheckpointCleaner
    {
        /// <summary>
        /// Removes what was saved of the game of a room, unless the room is playing another game that is being
        /// saved. Without this, a restart of the server would restore a game that already finished.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <exception cref="Data.Exceptions.DataAccessException">The saved game could not be removed.</exception>
        void RemoveIfForgotten(string roomCode);
    }
}
