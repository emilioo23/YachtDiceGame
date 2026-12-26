using System.Collections.Generic;

namespace YachtDice.Server.Logic.Friends
{
    /// <summary>
    /// Finds the data that a player sees of the own account and of each friend.
    /// </summary>
    public interface IFriendQueries : IFriendLookup
    {
        /// <summary>
        /// Gets the username that other players use to send a friend request to the player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The username of the player, or an empty text if the player does not exist.</returns>
        string GetUsername(string displayName);

        /// <summary>
        /// Gets the friends of the player with the avatar that each one shows.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The avatar of each friend by name, or an empty dictionary if the player has none.</returns>
        Dictionary<string, int> GetFriendAvatars(string displayName);
    }
}
