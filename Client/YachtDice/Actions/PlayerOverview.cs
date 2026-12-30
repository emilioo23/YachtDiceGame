using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Models;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Actions
{
    /// <summary>
    /// What the windows show about a player: the profile, the statistics and the achievements.
    /// </summary>
    public sealed class PlayerOverview
    {
        private readonly PlayerGateway _playerGateway;
        private readonly StatisticsGateway _statisticsGateway;
        private readonly AchievementGateway _achievementGateway;

        /// <summary>
        /// Initializes the overview with the gateways that read the data.
        /// </summary>
        /// <param name="playerGateway">Connection to the profiles of the players.</param>
        /// <param name="statisticsGateway">Connection to the results of the players.</param>
        /// <param name="achievementGateway">Connection to the achievements of the players.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PlayerOverview(
            PlayerGateway playerGateway,
            StatisticsGateway statisticsGateway,
            AchievementGateway achievementGateway)
        {
            _playerGateway = playerGateway ?? throw new ArgumentNullException(nameof(playerGateway),
                LogMessages.NullDependencyMessage);
            _statisticsGateway = statisticsGateway ?? throw new ArgumentNullException(nameof(statisticsGateway),
                LogMessages.NullDependencyMessage);
            _achievementGateway = achievementGateway ?? throw new ArgumentNullException(nameof(achievementGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Gets the statistics of the player.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The statistics.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<PlayerStatistics> GetStatisticsAsync(string playerName)
        {
            return await _statisticsGateway.GetStatisticsAsync(playerName);
        }

        /// <summary>
        /// Gets the profile of the player.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The profile.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<PlayerProfile> GetProfileAsync(string playerName)
        {
            return await _playerGateway.GetProfileAsync(playerName);
        }

        /// <summary>
        /// Gets every achievement of the game and tells which ones the player unlocked.
        /// </summary>
        /// <param name="session">Session of the player.</param>
        /// <returns>The achievements.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<List<Achievement>> GetAchievementsAsync(PlayerSession session)
        {
            return await _achievementGateway.GetAchievementsAsync(session.SessionToken, session.DisplayName);
        }

        /// <summary>
        /// Shows a notice for each achievement that the player unlocked since the last time it was checked.
        /// </summary>
        /// <param name="session">Session of the player.</param>
        /// <returns>A task that finishes when the notices are shown.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task ShowNewAchievementsAsync(PlayerSession session)
        {
            await new AchievementNotifier(session, _achievementGateway).ShowNewAchievementsAsync();
        }
    }
}
