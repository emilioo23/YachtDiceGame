using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using YachtDice.FriendServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the friends and the username of the player.
    /// </summary>
    public class FriendListGateway : FriendGatewayBase<FriendListServiceClient, IFriendListService>
    {
        /// <summary>
        /// Gets the friends of the player with the avatar that each one shows.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The avatar of each friend by name, ignoring the case of the name.</returns>
        public async Task<Dictionary<string, int>> GetFriendsAsync(string sessionToken, string displayName)
        {
            Dictionary<string, int> friends =
                await ExecuteAsync(client => client.GetFriends(sessionToken, displayName));

            return new Dictionary<string, int>(friends, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Gets the username that other players use to add the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The username of the player.</returns>
        public async Task<string> GetUsernameAsync(string sessionToken)
        {
            string username = await ExecuteAsync(client => client.GetUsername(sessionToken));

            return username;
        }
    }
}
