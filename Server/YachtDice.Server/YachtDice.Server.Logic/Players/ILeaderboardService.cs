using System.Collections.Generic;
using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Reads the players of the leaderboard, already in order.
    /// </summary>
    public interface ILeaderboardService
    {
        /// <summary>
        /// Gets the players with the most points, from the first place downwards. A tie in points is broken by
        /// the wins, and players who also have the same wins share the position. The player who asks always sees
        /// the own position: when it is not among the best players, it is added at the end.
        /// </summary>
        /// <param name="viewerName">Name of the player who looks at the leaderboard.</param>
        /// <returns>The entries of the leaderboard, in order.</returns>
        /// <exception cref="DataAccessException">The ranking could not be read.</exception>
        List<LeaderboardEntry> GetTopPlayers(string viewerName);
    }
}
