using System;
using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Saves the results of the games that finish.
    /// </summary>
    public interface IGameResultRepository
    {
        /// <summary>
        /// Saves the result of a game that just finished, with the players who took part in it, and updates
        /// the experience and the level of each player.
        /// </summary>
        /// <param name="gameResult">Result of the game.</param>
        /// <exception cref="ArgumentNullException">The result is null.</exception>
        /// <exception cref="DataAccessException">The database could not be updated.</exception>
        void Save(GameResultRecord gameResult);
    }
}
