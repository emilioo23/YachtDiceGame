using System;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations for the limits and the expiration of the friend requests.
    /// </summary>
    public interface IFriendRequestRepository : IFriendListRepository
    {
        /// <summary>
        /// Counts the friends of a player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The number of accepted friendships of the player.</returns>
        int CountFriends(int playerId);

        /// <summary>
        /// Counts the friend requests that a player sent and that are still waiting for an answer.
        /// </summary>
        /// <param name="playerId">Identifier of the player who sent the requests.</param>
        /// <returns>The number of pending requests sent by the player.</returns>
        int CountPendingSent(int playerId);

        /// <summary>
        /// Deletes the friend requests that are still waiting for an answer and were sent before a moment.
        /// </summary>
        /// <param name="sentBefore">Requests sent before this moment are deleted.</param>
        void RemoveExpiredRequests(DateTime sentBefore);
    }
}
