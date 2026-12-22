using System;
using System.Collections.Generic;
using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations for the locks that the login of a player can have.
    /// </summary>
    public interface IPlayerLockRepository : IPlayerLookup
    {
        /// <summary>
        /// Finds the lock that wrong passwords put on the login of a player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved lock, or an empty list if the account was never locked.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        List<AccountLock> FindLocks(int playerId);

        /// <summary>
        /// Saves the lock of the login of a player, replacing the previous one, so it lasts after a restart.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="lockType">Kind of lock.</param>
        /// <param name="lockedUntil">Moment, in UTC, when the lock ends.</param>
        /// <exception cref="DataAccessException">The lock could not be saved.</exception>
        void SaveLock(int playerId, string lockType, DateTime lockedUntil);
    }
}
