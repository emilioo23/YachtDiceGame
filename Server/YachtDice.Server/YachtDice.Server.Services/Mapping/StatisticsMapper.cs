using System.Collections.Generic;
using System.Linq;

namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using LogicPlayers = YachtDice.Server.Logic.Players;

    /// <summary>
    /// Converts the statistics, the leaderboard and the past games of the logic layer into data contracts.
    /// </summary>
    internal static class StatisticsMapper
    {
        /// <summary>
        /// Creates the data contract of the statistics of a player.
        /// </summary>
        /// <param name="statistics">Statistics of the logic layer.</param>
        /// <returns>The statistics for the client.</returns>
        public static Contracts.PlayerStatistics ToContract(LogicPlayers.PlayerStatistics statistics)
        {
            var contract = new Contracts.PlayerStatistics
            {
                GamesPlayed = statistics.GamesPlayed,
                Wins = statistics.Wins,
                BestScore = statistics.BestScore,
                WinRatePercentage = statistics.WinRatePercentage,
                Level = statistics.Level,
                Experience = statistics.Experience,
                GamesAgainstComputer = statistics.GamesAgainstComputer,
                WinsAgainstComputer = statistics.WinsAgainstComputer
            };

            return contract;
        }

        /// <summary>
        /// Creates the data contracts of the leaderboard.
        /// </summary>
        /// <param name="leaderboardEntries">Places of the logic layer.</param>
        /// <returns>The places for the client.</returns>
        public static List<Contracts.LeaderboardEntry> ToContract(
            List<LogicPlayers.LeaderboardEntry> leaderboardEntries)
        {
            return leaderboardEntries.Select(ToContract).ToList();
        }

        /// <summary>
        /// Creates the data contracts of the past games of a player.
        /// </summary>
        /// <param name="games">Games of the logic layer.</param>
        /// <returns>The games for the client.</returns>
        public static List<Contracts.GameHistoryEntry> ToContract(List<LogicPlayers.PlayedGameSummary> games)
        {
            return games.Select(ToContract).ToList();
        }

        /// <summary>
        /// Creates the data contracts of the scorecards of a past game.
        /// </summary>
        /// <param name="scorecards">Scorecards of the logic layer.</param>
        /// <returns>The scorecards for the client.</returns>
        public static List<Contracts.SavedScorecard> ToContract(List<LogicPlayers.SavedScorecard> scorecards)
        {
            return scorecards.Select(ToContract).ToList();
        }

        private static Contracts.LeaderboardEntry ToContract(LogicPlayers.LeaderboardEntry leaderboardEntry)
        {
            var contract = new Contracts.LeaderboardEntry
            {
                Position = leaderboardEntry.Position,
                DisplayName = leaderboardEntry.DisplayName,
                AvatarId = leaderboardEntry.AvatarId,
                TotalPoints = leaderboardEntry.TotalPoints,
                Wins = leaderboardEntry.Wins,
                GamesPlayed = leaderboardEntry.GamesPlayed,
                Level = leaderboardEntry.Level
            };

            return contract;
        }

        private static Contracts.GameHistoryEntry ToContract(LogicPlayers.PlayedGameSummary game)
        {
            var contract = new Contracts.GameHistoryEntry
            {
                PlayedAt = game.PlayedAt,
                GameId = game.GameId,
                IsWin = game.IsWin,
                IsAnnulled = game.IsAnnulled,
                OwnScore = game.OwnScore,
                BestOpponentScore = game.BestOpponentScore,
                Opponents = game.Opponents,
                IsAgainstComputer = game.IsAgainstComputer
            };

            return contract;
        }

        private static Contracts.SavedScorecard ToContract(LogicPlayers.SavedScorecard scorecard)
        {
            var contract = new Contracts.SavedScorecard
            {
                PlayerName = scorecard.PlayerName,
                Total = scorecard.Total,
                HasUpperBonus = scorecard.HasUpperBonus,
                YachtBonusCount = scorecard.YachtBonusCount,
                Scores = scorecard.Scores.Select(ToContract).ToList()
            };

            return contract;
        }

        private static Contracts.SavedScore ToContract(LogicPlayers.SavedScore score)
        {
            var contract = new Contracts.SavedScore
            {
                Category = score.Category,
                Points = score.Points,
                IsUsed = score.IsUsed
            };

            return contract;
        }
    }
}