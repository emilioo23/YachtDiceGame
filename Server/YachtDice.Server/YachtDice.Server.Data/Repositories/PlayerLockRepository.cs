using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the data access of the locks of the login.
    /// </summary>
    public class PlayerLockRepository : PlayerLookup, IPlayerLockRepository
    {
        /// <summary>
        /// Finds the lock that the login of a player has.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved lock, or an empty list if the account was never locked.</returns>
        /// <exception cref="Exceptions.DataAccessException">The database could not be queried.</exception>
        public List<AccountLock> FindLocks(int playerId)
        {
            List<AccountLock> locks = DatabaseOperation.Query(
                context => SelectLocks(context, playerId),
                LogMessages.LockQueryFailedMessage);

            return locks;
        }

        /// <summary>
        /// Saves the lock of the login of a player, replacing the previous one, so it lasts after a restart.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="lockType">Kind of lock.</param>
        /// <param name="lockedUntil">Moment, in UTC, when the lock ends.</param>
        /// <exception cref="Exceptions.DataAccessException">The lock could not be saved.</exception>
        public void SaveLock(int playerId, string lockType, DateTime lockedUntil)
        {
            var newLock = new AccountLock
            {
                PlayerId = playerId,
                LockType = lockType,
                LockedUntil = lockedUntil
            };

            DatabaseOperation.Save(context => ApplyLock(context, newLock), LogMessages.LockUpdateFailedMessage);
        }

        private static List<AccountLock> SelectLocks(YachtDiceContext context, int playerId)
        {
            Expression<Func<AccountLock, bool>> isSamePlayer = accountLock => accountLock.PlayerId == playerId;

            return context.AccountLock.Where(isSamePlayer).ToList();
        }

        private static void ApplyLock(YachtDiceContext context, AccountLock newLock)
        {
            AccountLock savedLock = context.AccountLock.Find(newLock.PlayerId);

            if (savedLock == null)
            {
                context.AccountLock.Add(newLock);
            }
            else
            {
                savedLock.LockType = newLock.LockType;
                savedLock.LockedUntil = newLock.LockedUntil;
            }
        }
    }
}
