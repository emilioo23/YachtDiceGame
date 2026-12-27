using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the results of the players.
    /// </summary>
    public class StatisticsGateway : PlayerGatewayBase<StatisticsServiceClient, IStatisticsService>
    {
        /// <summary>
        /// Gets the game statistics of a player.
        /// </summary>
        /// <param name="username">Username of the player.</param>
        /// <returns>The statistics of the player.</returns>
        public async Task<PlayerStatistics> GetStatisticsAsync(string username)
        {
            var player = new Player { Username = username };

            PlayerStatistics statistics = await ExecuteAsync(client => client.GetPlayerStatistics(player));

            return statistics;
        }

        /// <summary>
        /// Gets the leaderboard ranking entries and, when the player is not among the best ones, the own position.
        /// </summary>
        /// <param name="displayName">Name of the player who looks at the leaderboard.</param>
        /// <returns>The ranking, from the player with most points to the one with least.</returns>
        public async Task<List<LeaderboardEntry>> GetLeaderboardAsync(string displayName)
        {
            LeaderboardEntry[] leaderboardEntries = await ExecuteAsync(client => client.GetLeaderboard(displayName));

            return leaderboardEntries.ToList();
        }

        /// <summary>
        /// Gets the most recent games of a player, from the newest to the oldest.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The games of the player.</returns>
        public async Task<List<GameHistoryEntry>> GetGameHistoryAsync(string sessionToken, string playerName)
        {
            GameHistoryEntry[] games = await ExecuteAsync(client => client.GetGameHistory(sessionToken, playerName));

            return games.ToList();
        }

        /// <summary>
        /// Gets the scorecards of a past game.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player who asks.</param>
        /// <param name="gameId">Identifier of the game.</param>
        /// <returns>The scorecards of the registered players, or an empty list.</returns>
        public async Task<List<SavedScorecard>> GetGameScorecardsAsync(string sessionToken, int gameId)
        {
            SavedScorecard[] scorecards =
                await ExecuteAsync(client => client.GetGameScorecards(sessionToken, gameId));

            return scorecards.ToList();
        }
    }
}
