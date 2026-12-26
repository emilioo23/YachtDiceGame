using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.Players
{
    /// <summary>
    /// Operations that show the results of the players: statistics, leaderboard and past games.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IStatisticsService
    {
        /// <summary>
        /// Gets the statistics of a player.
        /// </summary>
        /// <param name="player">Player whose statistics are requested. Only the username is used.</param>
        /// <returns>The statistics of the player.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        PlayerStatistics GetPlayerStatistics(Player player);

        /// <summary>
        /// Gets the ranking of the best players and, when it is not among them, the position of the player who asks.
        /// </summary>
        /// <param name="displayName">Name of the player who looks at the ranking.</param>
        /// <returns>The ranking, from the player with most points to the one with least.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<LeaderboardEntry> GetLeaderboard(string displayName);

        /// <summary>
        /// Gets the most recent games of a player, from the newest to the oldest.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The games of the player.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<GameHistoryEntry> GetGameHistory(string sessionToken, string playerName);

        /// <summary>
        /// Gets the scorecards of a past game. Only a player who took part in the game can see them.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player who asks.</param>
        /// <param name="gameId">Identifier of the game.</param>
        /// <returns>The scorecards of the registered players, or an empty list.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<SavedScorecard> GetGameScorecards(string sessionToken, int gameId);
    }
}
