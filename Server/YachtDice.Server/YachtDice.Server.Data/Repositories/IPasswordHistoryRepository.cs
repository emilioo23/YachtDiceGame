using System;
using System.Collections.Generic;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Finds the passwords that a player had before and when they changed.
    /// </summary>
    public interface IPasswordHistoryRepository : IPlayerLookup
    {
        /// <summary>
        /// Gets the hashes of the last passwords of the player: the current one and the ones before it that are
        /// still remembered.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The hashes, from the newest to the oldest.</returns>
        List<string> FindRecentPasswordHashes(int playerId);

        /// <summary>
        /// Gets the moments when the player changed the password, from the newest to the oldest.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The moments in universal time, or an empty list if the password never changed.</returns>
        List<DateTime> FindPasswordChangeDates(int playerId);
    }
}
