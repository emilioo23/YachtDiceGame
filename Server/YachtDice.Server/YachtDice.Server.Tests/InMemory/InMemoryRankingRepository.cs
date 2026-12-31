using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Keeps the totals of the players in memory so the tests of the leaderboard do not need the database.
    /// </summary>
    internal sealed class InMemoryRankingRepository : IRankingRepository
    {
        private readonly List<PlayerRankingRecord> _rankingRecords = new List<PlayerRankingRecord>();

        /// <summary>
        /// Gets the totals of the players that were added.
        /// </summary>
        /// <returns>The totals of the players, or an empty list if none was added.</returns>
        public List<PlayerRankingRecord> GetRanking()
        {
            return _rankingRecords.ToList();
        }

        /// <summary>
        /// Adds the totals of a player, so the player appears in the ranking.
        /// </summary>
        /// <param name="record">Totals of the player.</param>
        public void AddRankingRecord(PlayerRankingRecord record)
        {
            _rankingRecords.Add(record);
        }
    }
}
