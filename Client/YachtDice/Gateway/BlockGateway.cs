using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.FriendServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the blocks between players.
    /// </summary>
    public class BlockGateway : FriendGatewayBase<BlockServiceClient, IBlockService>
    {
        /// <summary>
        /// Blocks another player: they stop being friends and cannot send requests to each other again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="blockedName">Name of the player who is blocked.</param>
        /// <returns>Outcome of the block.</returns>
        public async Task<FriendActionResultCode> BlockPlayerAsync(string sessionToken, string blockedName)
        {
            FriendActionResultCode result = await ExecuteAsync(client => client.BlockPlayer(sessionToken, blockedName));

            return result;
        }

        /// <summary>
        /// Removes a block that the player made. The two players do not become friends again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="blockedName">Name of the player who was blocked.</param>
        /// <returns>Outcome of the removal of the block.</returns>
        public async Task<FriendActionResultCode> UnblockPlayerAsync(string sessionToken, string blockedName)
        {
            FriendActionResultCode result =
                await ExecuteAsync(client => client.UnblockPlayer(sessionToken, blockedName));

            return result;
        }

        /// <summary>
        /// Gets the names of the players that the player blocked.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The names of the blocked players, or an empty list if there is none.</returns>
        public async Task<List<string>> GetBlockedPlayersAsync(string sessionToken)
        {
            string[] blockedNames = await ExecuteAsync(client => client.GetBlockedPlayers(sessionToken));

            return blockedNames.ToList();
        }
    }
}
