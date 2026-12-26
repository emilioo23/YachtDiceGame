using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.Friends
{
    /// <summary>
    /// Operations that let the players add friends, answer requests and remove friends.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IFriendService
    {
        /// <summary>
        /// Sends a friend request to the player who owns the username.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="targetUsername">Username of the player who will receive the request.</param>
        /// <returns>Outcome of the request.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        FriendRequestResultCode SendFriendRequest(string sessionToken, string targetUsername);

        /// <summary>
        /// Accepts or rejects a friend request that the player received.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="answer">Name of the player who sent the request and whether it is accepted.</param>
        /// <returns>Outcome of the answer.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        FriendActionResultCode RespondToFriendRequest(string sessionToken, FriendRequestAnswer answer);

        /// <summary>
        /// Removes a friend from the list of the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="friendName">Name of the friend to remove.</param>
        /// <returns>Outcome of the removal.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        FriendActionResultCode RemoveFriend(string sessionToken, string friendName);

        /// <summary>
        /// Gets the names of the players who sent a friend request that the player has not answered.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The names of the players who sent a request, or an empty list if there is none.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<string> GetFriendRequests(string sessionToken);
    }
}
