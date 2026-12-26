using System.Collections.Generic;

namespace YachtDice.Server.Logic.Friends
{
    /// <summary>
    /// Blocks and unblocks players, so they cannot send friend requests to each other.
    /// </summary>
    public interface IPlayerBlockService
    {
        /// <summary>
        /// Blocks another player: they stop being friends, a pending request between them is dropped and neither
        /// of them can send a request to the other again.
        /// </summary>
        /// <param name="displayName">Name of the player who blocks.</param>
        /// <param name="blockedName">Name of the player who is blocked.</param>
        /// <returns>Outcome of the block.</returns>
        FriendActionStatus BlockPlayer(string displayName, string blockedName);

        /// <summary>
        /// Removes a block that the player made. Only the player who blocked can remove it, and the two players
        /// do not become friends again: one of them has to send a new request.
        /// </summary>
        /// <param name="displayName">Name of the player who blocked.</param>
        /// <param name="blockedName">Name of the player who was blocked.</param>
        /// <returns>Outcome of the removal of the block.</returns>
        FriendActionStatus UnblockPlayer(string displayName, string blockedName);

        /// <summary>
        /// Gets the names of the players that the player blocked.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The names of the blocked players, or an empty list if there is none.</returns>
        List<string> GetBlockedNames(string displayName);
    }
}
