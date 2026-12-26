using System.Collections.Generic;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Reads the games that were in progress when the server stopped.
    /// </summary>
    public interface IGameCheckpointReader
    {
        /// <summary>
        /// Reads every saved game so the server can restore it, and keeps saving those games.
        /// </summary>
        /// <returns>The saved games, or an empty list if there is none.</returns>
        /// <exception cref="Data.Exceptions.DataAccessException">The saved games could not be read.</exception>
        List<GameSnapshot> LoadAll();
    }
}
