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
    public class LeaderboardService : ILeaderboardService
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

        private List<LeaderboardEntry> AssignPositions(List<PlayerRankingRecord> rankingRecords)
        {
            List<PlayerRankingRecord> orderedRecords = rankingRecords
                .OrderByDescending(rankingRecord => rankingRecord.TotalPoints)
                .ThenByDescending(rankingRecord => rankingRecord.Wins)
                .ThenBy(rankingRecord => rankingRecord.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var leaderboardEntries = new List<LeaderboardEntry>();
            int position = FirstPosition;

            for (int recordIndex = 0; recordIndex < orderedRecords.Count; recordIndex++)
            {
                bool isTiedWithPrevious = recordIndex > 0
                    && IsTied(orderedRecords[recordIndex - 1], orderedRecords[recordIndex]);

                if (!isTiedWithPrevious)
                {
                    position = recordIndex + FirstPosition;
                }

                leaderboardEntries.Add(CreateLeaderboardEntry(orderedRecords[recordIndex], position));
            }

            return leaderboardEntries;
        }

        private static bool IsTied(PlayerRankingRecord previousRecord, PlayerRankingRecord currentRecord)
        {
            return previousRecord.TotalPoints == currentRecord.TotalPoints && previousRecord.Wins == currentRecord.Wins;
        }

        private LeaderboardEntry CreateLeaderboardEntry(PlayerRankingRecord rankingRecord, int position)
        {
            var leaderboardEntry = new LeaderboardEntry
            {
                Position = position,
                DisplayName = rankingRecord.DisplayName,
                AvatarId = rankingRecord.AvatarId,
                TotalPoints = rankingRecord.TotalPoints,
                Wins = rankingRecord.Wins,
                GamesPlayed = rankingRecord.GamesPlayed,
                Level = _levelTable.GetLevel(LevelTable.CorrectExperience(rankingRecord.Experience))
            };

            return leaderboardEntry;
        }
    }
}
