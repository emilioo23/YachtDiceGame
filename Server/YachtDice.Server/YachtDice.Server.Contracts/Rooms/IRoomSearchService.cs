using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.Rooms
{
    /// <summary>
    /// Operations that find a room to enter.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IRoomSearchService
    {
        /// <summary>
        /// Gets the rooms that wait for players, public and private. The game of a room that already started
        /// is not listed. The codes of the rooms are not sent.
        /// </summary>
        /// <returns>A short description of each room that waits for players.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<RoomSummary> GetRoomList();

        /// <summary>
        /// Looks for a game in progress that the player of the session left and can still join again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The code of the room, or an empty string if the player has no pending game.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        string FindPendingRoom(string sessionToken);
    }
}
