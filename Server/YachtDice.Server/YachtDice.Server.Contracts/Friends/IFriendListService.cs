using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.Friends
{
    /// <summary>
    /// Operations that show a player the own username and the friends.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IFriendListService
    {
        /// <summary>
        /// Gets the friends of the player with the avatar that each one shows.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The avatar of each friend by name, or an empty dictionary if the player has none.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        Dictionary<string, int> GetFriends(string sessionToken, string displayName);

        /// <summary>
        /// Gets the username that other players use to send a friend request to the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The username of the player, or an empty text if the player does not exist.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        string GetUsername(string sessionToken);
    }
}
