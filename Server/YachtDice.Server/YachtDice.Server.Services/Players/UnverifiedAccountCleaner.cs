using System;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services.Players
{
    using LogicAuth = YachtDice.Server.Logic.Authentication;
    using LogicGame = YachtDice.Server.Logic.Game;
    using LogicLogging = YachtDice.Server.Logic.Logging;

    /// <summary>
    /// Deletes every hour the accounts that never confirmed their email.
    /// </summary>
    public class UnverifiedAccountCleaner
    {
        private const int CleanupIntervalSeconds = 3600;

        private readonly LogicAuth.IRegistrationService _registrationLogic;
        private readonly LogicLogging.AppLogger _logger =
            new LogicLogging.AppLogger(typeof(UnverifiedAccountCleaner));

        private LogicGame.TurnClock _cleanupClock;

        /// <summary>
        /// Initializes a new instance of the UnverifiedAccountCleaner class.
        /// </summary>
        /// <param name="registrationLogic">The rules that decide which accounts are deleted.</param>
        /// <exception cref="ArgumentNullException">The registration logic is null.</exception>
        public UnverifiedAccountCleaner(LogicAuth.IRegistrationService registrationLogic)
        {
            _registrationLogic = registrationLogic
                ?? throw new ArgumentNullException(nameof(registrationLogic),
                    LogMessages.AccountCleanerNullDependencyMessage);
        }

        /// <summary>
        /// Starts deleting accounts. The server calls it once, before it receives players.
        /// </summary>
        public void Start()
        {
            _cleanupClock = StartCleanupClock();
        }

        private LogicGame.TurnClock StartCleanupClock()
        {
            return new LogicGame.TurnClock(
                LogicGame.TurnClock.NoTurnNumber,
                CleanupIntervalSeconds,
                RemoveUnverifiedAccounts);
        }

        private void RemoveUnverifiedAccounts()
        {
            try
            {
                int removedCount = _registrationLogic.RemoveUnverifiedAccounts(DateTime.UtcNow);

                if (removedCount > 0)
                {
                    _logger.Info(LogMessages.RemovedAccountsLogMessage);
                }
            }
            finally
            {
                _cleanupClock.Dispose();
                _cleanupClock = StartCleanupClock();
            }
        }
    }
}
