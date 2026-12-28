using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.TwoFactor
{
    using Contracts = YachtDice.Server.Contracts.TwoFactor;
    using LogicAuthentication = YachtDice.Server.Logic.Authentication;

    /// <summary>
    /// Changes the password of a player who is logged in and shows the last changes of security.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class AccountSecurityService : ServiceBase, Contracts.IAccountSecurityService
    {
        private readonly LogicAuthentication.IPasswordChangeService _passwordService;

        /// <summary>
        /// Initializes a new instance of the AccountSecurityService class.
        /// </summary>
        /// <param name="passwordService">The service that changes the password of a player who is logged in.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public AccountSecurityService(LogicAuthentication.IPasswordChangeService passwordService, SessionAccess access)
            : base(access)
        {
            _passwordService = passwordService
                ?? throw new ArgumentNullException(nameof(passwordService),
                    LogMessages.AccountSecurityNullDependencyMessage);
        }

        /// <summary>
        /// Changes the password of the player who is logged in.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="change">Current password and new password.</param>
        /// <returns>The result of the change.</returns>
        public Contracts.PasswordChangeResultCode ChangePassword(string sessionToken, Contracts.PasswordChange change)
        {
            Contracts.PasswordChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessPasswordChange(playerName, change));

            return result;
        }

        /// <summary>
        /// Gets the last change of password of the player and the last lock of the account, if it was recent.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The summary of the security of the account.</returns>
        public Contracts.SecuritySummary GetSecuritySummary(string sessionToken)
        {
            Contracts.SecuritySummary summary =
                ExecuteForPlayer(sessionToken, playerName => ProcessSecuritySummary(playerName));

            return summary;
        }

        private Contracts.SecuritySummary ProcessSecuritySummary(string displayName)
        {
            LogicAuthentication.SecuritySummary summary = _passwordService.GetSecuritySummary(displayName);

            var contract = new Contracts.SecuritySummary
            {
                HasPasswordChange = summary.HasPasswordChange,
                LastPasswordChange = summary.LastPasswordChange,
                HasRecentLock = summary.HasRecentLock,
                LockedUntil = summary.LockedUntil,
                LockReason = summary.LockReason
            };

            return contract;
        }

        private Contracts.PasswordChangeResultCode ProcessPasswordChange(
            string displayName,
            Contracts.PasswordChange change)
        {
            LogicAuthentication.PasswordChangeStatus status =
                _passwordService.ChangePassword(displayName, change?.CurrentPassword, change?.NewPassword);

            return Mapping.EnumMapper.Map<
                LogicAuthentication.PasswordChangeStatus,
                Contracts.PasswordChangeResultCode>(status);
        }
    }
}
