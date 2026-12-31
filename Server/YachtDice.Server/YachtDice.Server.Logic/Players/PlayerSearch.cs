using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Searches the account of a player by name for the services that receive the name from the client.
    /// </summary>
    internal static class PlayerSearch
    {
        /// <summary>
        /// Finds the account with a name. A blank name does not reach the database.
        /// </summary>
        /// <param name="playerLookup">Repository where the player is searched.</param>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The player, or null if the name is blank or nobody has it.</returns>
        internal static Player FindByName(IPlayerLookup playerLookup, string displayName)
        {
            var matchingPlayers = new List<Player>();

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                matchingPlayers = playerLookup.FindByName(displayName);
            }

            return matchingPlayers.FirstOrDefault();
        }
    }
}
