using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.RoomServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the rooms that wait for players and to the pending game of a player.
    /// </summary>
    public class RoomListGateway : RoomGatewayBase<RoomSearchServiceClient, IRoomSearchService>
    {
        /// <summary>
        /// Gets the rooms whose game did not start, public and private.
        /// </summary>
        /// <returns>A short description of each room.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<List<RoomSummary>> GetRoomsAsync()
        {
            RoomSummary[] rooms = await ExecuteAsync(client => client.GetRoomList());

            return rooms.ToList();
        }

        /// <summary>
        /// Looks for a match in progress that the player left and can still join again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The code of the room, or an empty string if there is no pending match.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<string> FindPendingRoomAsync(string sessionToken)
        {
            string roomCode = await ExecuteAsync(client => client.FindPendingRoom(sessionToken));

            return roomCode;
        }
    }
}
