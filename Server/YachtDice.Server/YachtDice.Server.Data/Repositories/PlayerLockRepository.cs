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
        /// <inheritdoc />
        public List<AccountLock> FindLocks(int playerId)
        {
            Expression<Func<AccountLock, bool>> isSamePlayer = accountLock => accountLock.PlayerId == playerId;

            return DatabaseOperation.Query(
                context => context.AccountLock.Where(isSamePlayer).ToList(),
                LogMessages.LockQueryFailedMessage);
        }

        /// <inheritdoc />
        public void SaveLock(int playerId, string lockType, DateTime lockedUntil)
        {
            DatabaseOperation.Save(
                context => ApplyLock(context, new AccountLock
                {
                    PlayerId = playerId,
                    LockType = lockType,
                    LockedUntil = lockedUntil
                }),
                LogMessages.LockUpdateFailedMessage);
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
