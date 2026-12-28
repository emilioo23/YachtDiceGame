using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Authentication
{
    using Contracts = YachtDice.Server.Contracts.Authentication;
    using LogicAuth = YachtDice.Server.Logic.Authentication;

    /// <summary>
    /// Lets a player who forgot the password choose a new one with a code sent by email.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class PasswordRecoveryService : ServiceBase, Contracts.IPasswordRecoveryService
    {
        private readonly LogicAuth.IPasswordRecoveryService _passwordRecoveryService;

        /// <summary>
        /// Initializes a new instance of the PasswordRecoveryService class.
        /// </summary>
        /// <param name="passwordRecoveryService">The service that sends the code and changes the password.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PasswordRecoveryService(LogicAuth.IPasswordRecoveryService passwordRecoveryService, SessionAccess access)
            : base(access)
        {
            _passwordRecoveryService = passwordRecoveryService
                ?? throw new ArgumentNullException(nameof(passwordRecoveryService),
                    LogMessages.PasswordRecoveryNullDependencyMessage);
        }

        /// <summary>
        /// Sends a password recovery code to the email of the account.
        /// </summary>
        /// <param name="email">Email of the account to recover.</param>
        /// <param name="culture">Culture or language code preferred by the player.</param>
        /// <returns>Outcome of the request.</returns>
        public Contracts.PasswordResetRequestResultCode RequestPasswordReset(string email, string culture)
        {
            Contracts.PasswordResetRequestResultCode result =
                Execute(email, () => ProcessPasswordResetRequest(email, culture));

            return result;
        }

        /// <summary>
        /// Checks the recovery code and, if it is correct, changes the password of the account.
        /// </summary>
        /// <param name="data">Email, code and new password written by the player.</param>
        /// <returns>Outcome of the confirmation.</returns>
        public Contracts.PasswordResetResultCode ConfirmPasswordReset(Contracts.PasswordResetData data)
        {
            Contracts.PasswordResetResultCode result = Execute(data, () => ProcessPasswordResetConfirmation(data));

            return result;
        }

        private Contracts.PasswordResetRequestResultCode ProcessPasswordResetRequest(string email, string culture)
        {
            LogicAuth.PasswordResetRequestStatus logicResult =
                _passwordRecoveryService.RequestReset(email, Mapping.CultureParser.Parse(culture));

            return Mapping.EnumMapper.Map<
                LogicAuth.PasswordResetRequestStatus,
                Contracts.PasswordResetRequestResultCode>(
                logicResult);
        }

        private Contracts.PasswordResetResultCode ProcessPasswordResetConfirmation(Contracts.PasswordResetData data)
        {
            LogicAuth.PasswordResetStatus logicResult =
                _passwordRecoveryService.ConfirmReset(data.Email, data.Code, data.NewPassword);

            return Mapping.EnumMapper.Map<LogicAuth.PasswordResetStatus, Contracts.PasswordResetResultCode>(
                logicResult);
        }
    }
}
