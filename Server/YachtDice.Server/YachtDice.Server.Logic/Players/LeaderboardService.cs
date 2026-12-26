using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Puts the players in order for the leaderboard, with the level that each one has.
    /// </summary>
    public class LeaderboardService
    {
        private const int FirstPosition = 1;
        private const int MaxLeaderboardEntries = 100;

        private readonly IRankingRepository _rankingRepository;
        private readonly LevelTable _levelTable;

        /// <summary>
        /// Initializes the service with the data access and the table of levels it needs.
        /// </summary>
        /// <param name="rankingRepository">Repository used to read the totals of the players.</param>
        /// <param name="levelTable">Experience that each level needs, used to calculate the level.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public LeaderboardService(IRankingRepository rankingRepository, LevelTable levelTable)
        {
            _rankingRepository = rankingRepository
                ?? throw new ArgumentNullException(nameof(rankingRepository),
                    LogMessages.LeaderboardNullDependencyMessage);
            _levelTable = levelTable
                ?? throw new ArgumentNullException(nameof(levelTable), LogMessages.LeaderboardNullDependencyMessage);
        }

        /// <summary>
        /// Gets the players with the most points, from the first place downwards. A tie in points is broken by
        /// the wins, and players who also have the same wins share the position. The player who asks always sees
        /// the own position: when it is not among the best players, it is added at the end.
        /// </summary>
        /// <param name="viewerName">Name of the player who looks at the leaderboard.</param>
        /// <returns>The entries of the leaderboard, in order.</returns>
        /// <exception cref="DataAccessException">The ranking could not be read.</exception>
        public List<LeaderboardEntry> GetTopPlayers(string viewerName)
        {
            List<LeaderboardEntry> ranking = AssignPositions(_rankingRepository.GetRanking());
            List<LeaderboardEntry> visibleEntries = ranking.Take(MaxLeaderboardEntries).ToList();
            Func<LeaderboardEntry, bool> isViewer =
                leaderboardEntry => string.Equals(
                    leaderboardEntry.DisplayName,
                    viewerName,
                    StringComparison.OrdinalIgnoreCase);
            List<LeaderboardEntry> viewerOutsideTop = ranking.Skip(MaxLeaderboardEntries).Where(isViewer).ToList();

            visibleEntries.AddRange(viewerOutsideTop);

            return visibleEntries;
        }

        private List<LeaderboardEntry> AssignPositions(List<PlayerRankingRecord> records)
        {
            List<PlayerRankingRecord> ordered = records
                .OrderByDescending(record => record.TotalPoints)
                .ThenByDescending(record => record.Wins)
                .ThenBy(record => record.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var entries = new List<LeaderboardEntry>();
            int position = FirstPosition;

            for (int index = 0; index < ordered.Count; index++)
            {
                bool isTiedWithPrevious = index > 0 && IsTied(ordered[index - 1], ordered[index]);

                if (!isTiedWithPrevious)
                {
                    position = index + FirstPosition;
                }

                entries.Add(CreateLeaderboardEntry(ordered[index], position));
            }

            return entries;
        }

        private static bool IsTied(PlayerRankingRecord previous, PlayerRankingRecord current)
        {
            return previous.TotalPoints == current.TotalPoints && previous.Wins == current.Wins;
        }

        private LeaderboardEntry CreateLeaderboardEntry(PlayerRankingRecord record, int position)
        {
            var leaderboardEntry = new LeaderboardEntry
            {
                Position = position,
                DisplayName = record.DisplayName,
                AvatarId = record.AvatarId,
                TotalPoints = record.TotalPoints,
                Wins = record.Wins,
                GamesPlayed = record.GamesPlayed,
                Level = _levelTable.GetLevel(record.Experience)
            };

            return leaderboardEntry;
        }
    }
}
