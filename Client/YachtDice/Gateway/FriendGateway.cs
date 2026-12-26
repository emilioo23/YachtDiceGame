using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.FriendServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the friend requests of the server.
    /// </summary>
    public class FriendGateway : FriendGatewayBase<FriendServiceClient, IFriendService>
    {
        /// <summary>
        /// Sends a friend request to the player who owns the username.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="targetUsername">Username of the player who will receive the request.</param>
        /// <returns>Outcome of the request.</returns>
        public async Task<FriendRequestResultCode> SendRequestAsync(string sessionToken, string targetUsername)
        {
            FriendRequestResultCode result =
                await ExecuteAsync(client => client.SendFriendRequest(sessionToken, targetUsername));

            return result;
        }

        /// <summary>
        /// Accepts or rejects a friend request that the player received.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="answer">Name of the player who sent the request and whether it is accepted.</param>
        /// <returns>Outcome of the answer.</returns>
        public async Task<FriendActionResultCode> RespondAsync(string sessionToken, FriendRequestAnswer answer)
        {
            FriendActionResultCode result =
                await ExecuteAsync(client => client.RespondToFriendRequest(sessionToken, answer));

            return result;
        }

        /// <summary>
        /// Removes a friend from the list of the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="friendName">Name of the friend to remove.</param>
        /// <returns>Outcome of the removal.</returns>
        public async Task<FriendActionResultCode> RemoveFriendAsync(string sessionToken, string friendName)
        {
            FriendActionResultCode result = await ExecuteAsync(client => client.RemoveFriend(sessionToken, friendName));

            return result;
        }

        /// <summary>
        /// Gets the names of the players who sent a friend request that the player has not answered.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The names of the players who sent a request.</returns>
        public async Task<List<string>> GetRequestsAsync(string sessionToken)
        {
            string[] requesters = await ExecuteAsync(client => client.GetFriendRequests(sessionToken));

            return requesters.ToList();
        }
    }
}
