using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.RoomServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to what the host decides about the players and to the history of the
    /// expulsions.
    /// </summary>
    public class RoomModerationGateway : GatewayBase<RoomModerationServiceClient, IRoomModerationService>
    {
        /// <summary>
        /// Asks the server to expel another player from the room. Only the host can do it, and only before the
        /// game starts. When it is done, the server tells every player of the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="targetPlayerId">Identifier of the player to expel.</param>
        /// <returns>Outcome of the expulsion.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<RoomResultCode> KickPlayerAsync(RoomMember host, string targetPlayerId)
        {
            RoomResultCode result = await ExecuteAsync(client => client.KickPlayer(host, targetPlayerId));

            return result;
        }

        /// <summary>
        /// Asks the server to make another player the host of the room. Only the current host can do it. When
        /// it is done, the server tells every player of the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="newHostId">Identifier of the player who becomes the host.</param>
        /// <returns>Outcome of the change.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<RoomResultCode> TransferHostAsync(RoomMember host, string newHostId)
        {
            RoomResultCode result = await ExecuteAsync(client => client.TransferHost(host, newHostId));

            return result;
        }

        /// <summary>
        /// Gets the latest expulsions where the player was the host or the expelled player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The expulsions from the newest to the oldest.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<List<KickHistoryEntry>> GetKickHistoryAsync(string sessionToken)
        {
            KickHistoryEntry[] kickHistory = await ExecuteAsync(client => client.GetKickHistory(sessionToken));

            return kickHistory.ToList();
        }
    }
}
