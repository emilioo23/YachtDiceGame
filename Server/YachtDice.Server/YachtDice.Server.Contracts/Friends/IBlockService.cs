using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.Friends
{
    /// <summary>
    /// Operations that let the players block other players.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IBlockService
    {
        /// <summary>
        /// Blocks another player: they stop being friends and cannot send requests to each other again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="blockedName">Name of the player who is blocked.</param>
        /// <returns>Outcome of the block.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        FriendActionResultCode BlockPlayer(string sessionToken, string blockedName);

        /// <summary>
        /// Removes a block that the player made. The two players do not become friends again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="blockedName">Name of the player who was blocked.</param>
        /// <returns>Outcome of the removal of the block.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        FriendActionResultCode UnblockPlayer(string sessionToken, string blockedName);

        /// <summary>
        /// Gets the names of the players that the player blocked.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The names of the blocked players, or an empty list if there is none.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<string> GetBlockedPlayers(string sessionToken);
    }
}
