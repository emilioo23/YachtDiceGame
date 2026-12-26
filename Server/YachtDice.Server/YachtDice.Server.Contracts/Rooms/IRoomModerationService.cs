using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.Rooms
{
    /// <summary>
    /// Operations of the host over the other players of the room and the history of the expulsions.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IRoomModerationService
    {
        /// <summary>
        /// Takes another player out of the room and tells everyone. Only the host can do it, also during the
        /// game. The expelled player cannot come back. The expulsion is written in the log of the server.
        /// </summary>
        /// <param name="host">Room and identifier of the host who expels the player.</param>
        /// <param name="targetPlayerId">Identifier of the player to expel.</param>
        /// <returns>Outcome of the expulsion.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        RoomResultCode KickPlayer(RoomMember host, string targetPlayerId);

        /// <summary>
        /// Makes another player of the room the host and tells everyone. Only the current host can do it.
        /// </summary>
        /// <param name="host">Room and identifier of the current host.</param>
        /// <param name="newHostId">Identifier of the player who becomes the host.</param>
        /// <returns>Outcome of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        RoomResultCode TransferHost(RoomMember host, string newHostId);

        /// <summary>
        /// Gets the latest expulsions where the player was the host or the expelled player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The expulsions from the newest to the oldest, or an empty list if there is none.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<KickHistoryEntry> GetKickHistory(string sessionToken);
    }
}
