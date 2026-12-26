using System.Collections.Generic;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Reads the totals that the leaderboard of the players needs.
    /// </summary>
    public interface IRankingRepository
    {
        /// <summary>
        /// Gets the totals of every player who finished at least one game, so each player has a position.
        /// </summary>
        /// <returns>The totals of the players, or an empty list if there are no games played.</returns>
        List<PlayerRankingRecord> GetRanking();
    }
}
