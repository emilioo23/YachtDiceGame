using System;
using System.Collections.Generic;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Players
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using LogicPlayers = YachtDice.Server.Logic.Players;

    /// <summary>
    /// Shows the results of the players: statistics, leaderboard and past games.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class StatisticsService : ServiceBase, Contracts.IStatisticsService
    {
        private readonly LogicPlayers.IPlayerStatisticsService _statisticsService;
        private readonly LogicPlayers.ILeaderboardService _leaderboardService;

        /// <summary>
        /// Initializes a new instance of the StatisticsService class.
        /// </summary>
        /// <param name="statisticsService">Logic that calculates the statistics of the players.</param>
        /// <param name="leaderboardService">Logic that puts the players in order.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public StatisticsService(
            LogicPlayers.IPlayerStatisticsService statisticsService,
            LogicPlayers.ILeaderboardService leaderboardService,
            SessionAccess access)
            : base(access)
        {
            _statisticsService = statisticsService
                ?? throw new ArgumentNullException(nameof(statisticsService),
                    LogMessages.StatisticsNullDependencyMessage);
            _leaderboardService = leaderboardService
                ?? throw new ArgumentNullException(nameof(leaderboardService),
                    LogMessages.StatisticsNullDependencyMessage);
        }

        /// <summary>
        /// Gets the statistics of a player.
        /// </summary>
        /// <param name="player">Player whose statistics are requested. Only the username is used.</param>
        /// <returns>The statistics of the player.</returns>
        public Contracts.PlayerStatistics GetPlayerStatistics(Contracts.Player player)
        {
            Contracts.PlayerStatistics statistics = Execute(player, () => ProcessPlayerStatistics(player));

            return statistics;
        }

        /// <summary>
        /// Gets the ranking of the best players and, when it is not among them, the position of the player who asks.
        /// </summary>
        /// <param name="displayName">Name of the player who looks at the ranking.</param>
        /// <returns>The ranking, from the player with most points to the one with least.</returns>
        public List<Contracts.LeaderboardEntry> GetLeaderboard(string displayName)
        {
            return Execute(displayName, () => ProcessLeaderboard(displayName));
        }

        /// <inheritdoc />
        public List<Contracts.GameHistoryEntry> GetGameHistory(string sessionToken, string playerName)
        {
            List<Contracts.GameHistoryEntry> history =
                Execute(playerName, () => ProcessGameHistory(ResolvePlayerName(sessionToken, playerName)));

            return history;
        }

        /// <inheritdoc />
        public List<Contracts.SavedScorecard> GetGameScorecards(string sessionToken, int gameId)
        {
            List<Contracts.SavedScorecard> scorecards = ExecuteForPlayer(
                sessionToken,
                playerName => Mapping.StatisticsMapper.ToContract(
                    _statisticsService.GetScorecards(playerName, gameId)));

            return scorecards;
        }

        private Contracts.PlayerStatistics ProcessPlayerStatistics(Contracts.Player player)
        {
            return Mapping.StatisticsMapper.ToContract(_statisticsService.GetStatistics(player.Username));
        }

        private List<Contracts.GameHistoryEntry> ProcessGameHistory(string playerName)
        {
            return Mapping.StatisticsMapper.ToContract(_statisticsService.GetRecentGames(playerName));
        }

        private List<Contracts.LeaderboardEntry> ProcessLeaderboard(string displayName)
        {
            return Mapping.StatisticsMapper.ToContract(_leaderboardService.GetTopPlayers(displayName));
        }
    }
}
