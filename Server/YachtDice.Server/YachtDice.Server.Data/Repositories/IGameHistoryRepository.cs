using System.Collections.Generic;
using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Finds the results of the games already played.
    /// </summary>
    public interface IGameHistoryRepository
    {
        /// <summary>
        /// Gets the result of every game that a player played, without the annulled ones.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The results of the player, or an empty list if there are none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        List<GameHistoryPlayer> FindByPlayerId(int playerId);

        /// <summary>
        /// Gets the result of every game that a player played against at least one computer player, without the
        /// annulled ones.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The results of the player, or an empty list if there are none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        List<GameHistoryPlayer> FindComputerGames(int playerId);

        /// <summary>
        /// Gets the most recent games of a player, with the score of every player who took part in them.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="maxGames">Maximum number of games to return.</param>
        /// <returns>One record for each player of each game, or an empty list if the player has no games.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        List<PlayedGameRecord> FindRecentGames(int playerId, int maxGames);

        /// <summary>
        /// Finds the saved scorecards of a game, one for each player. The name is null in the ones of the computer.
        /// </summary>
        /// <param name="gameId">Identifier of the game.</param>
        /// <returns>The scorecards, or an empty list if the game has none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        List<ScorecardRecord> FindScorecards(int gameId);
    }
}
