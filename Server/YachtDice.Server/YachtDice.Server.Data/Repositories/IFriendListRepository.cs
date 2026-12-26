using System.Collections.Generic;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Finds the friendships of the players without changing them.
    /// </summary>
    public interface IFriendListRepository
    {
        /// <summary>
        /// Finds the friendships between two players, no matter who sent the request.
        /// </summary>
        /// <param name="firstPlayerId">Identifier of the first player.</param>
        /// <param name="secondPlayerId">Identifier of the second player.</param>
        /// <returns>The friendships found, or an empty list if there is none.</returns>
        List<Friendship> FindBetween(int firstPlayerId, int secondPlayerId);

        /// <summary>
        /// Finds the players who are friends of the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The friends, or an empty list if the player has none.</returns>
        List<Player> FindFriends(int playerId);

        /// <summary>
        /// Finds the players who sent a friend request to the player that has not been answered.
        /// </summary>
        /// <param name="playerId">Identifier of the player who received the requests.</param>
        /// <returns>The players who sent a request, or an empty list if there is none.</returns>
        List<Player> FindPendingRequesters(int playerId);

        /// <summary>
        /// Finds the players that the player blocked.
        /// </summary>
        /// <param name="playerId">Identifier of the player who blocked them.</param>
        /// <returns>The blocked players, or an empty list if there is none.</returns>
        List<Player> FindBlockedBy(int playerId);
    }
}
