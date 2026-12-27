using System.Collections.Generic;
using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Reads the statistics, the past games and the saved scorecards of a player.
    /// </summary>
    public interface IPlayerStatisticsService
    {
        /// <summary>
        /// Gets the statistics of the player with the given display name or username.
        /// </summary>
        /// <param name="playerName">Display name or username of the player.</param>
        /// <returns>The statistics; they are empty if the player does not exist.</returns>
        PlayerStatistics GetStatistics(string playerName);

        /// <summary>
        /// Gets the most recent games of a player, from the newest to the oldest.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The games of the player, or an empty list if the player does not exist or has no games.</returns>
        /// <exception cref="DataAccessException">The history could not be read.</exception>
        List<PlayedGameSummary> GetRecentGames(string playerName);

        /// <summary>
        /// Gets the scorecards of a past game. Only a player who took part in the game can see them.
        /// </summary>
        /// <param name="playerName">Name of the player who asks.</param>
        /// <param name="gameId">Identifier of the game.</param>
        /// <returns>The scorecards of the registered players; an empty list if the player did not take part.</returns>
        /// <exception cref="DataAccessException">The scorecards could not be read.</exception>
        List<SavedScorecard> GetScorecards(string playerName, int gameId);
    }
}
