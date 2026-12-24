using System.Collections.Generic;

namespace YachtDice.Server.Logic.Friends
{
    /// <summary>
    /// Finds the friends of a player. The classes that only need to know who is a friend of whom receive it, so
    /// they do not depend on the operations that change the friendships.
    /// </summary>
    public interface IFriendLookup : IPlayerIdFinder
    {
        /// <summary>
        /// Gets the names of the friends of the player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The names of the friends, or an empty list if the player has none.</returns>
        List<string> GetFriendNames(string displayName);
    }
}
