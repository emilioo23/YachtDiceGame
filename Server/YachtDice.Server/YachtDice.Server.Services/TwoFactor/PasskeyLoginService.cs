using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.TwoFactor
{
    using Contracts = YachtDice.Server.Contracts.TwoFactor;
    using AuthenticationContracts = YachtDice.Server.Contracts.Authentication;
    using LogicAuthentication = YachtDice.Server.Logic.Authentication;
    using LogicPasskeys = YachtDice.Server.Logic.Passkeys;

    /// <summary>
    /// Logs a player in with a passkey.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class PasskeyLoginService : ServiceBase, Contracts.IPasskeyLoginService
    {
        private readonly LogicPasskeys.IPasskeyLoginService _passkeyLoginService;

        /// <summary>
        /// Initializes a new instance of the PasskeyLoginService class.
        /// </summary>
        /// <param name="passkeyLoginService">The service that checks the passkeys.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PasskeyLoginService(LogicPasskeys.IPasskeyLoginService passkeyLoginService, SessionAccess access)
            : base(access)
        {
            _passkeyLoginService = passkeyLoginService
                ?? throw new ArgumentNullException(nameof(passkeyLoginService),
                    LogMessages.PasskeyLoginNullDependencyMessage);
        }

        /// <summary>
        /// Gives the challenge to log in with a passkey. The player is not known yet, so no session is needed.
        /// </summary>
        /// <returns>The challenge.</returns>
        public Contracts.PasskeyChallengeData BeginPasskeyLogin()
        {
            Contracts.PasskeyChallengeData challenge =
                Execute(() => Mapping.PasskeyMapper.ToContract(_passkeyLoginService.BeginLogin()));

            return challenge;
        }

        /// <summary>
        /// Checks the answer of the authenticator and, if it is valid, logs the player in.
        /// </summary>
        /// <param name="assertion">Answer of the authenticator.</param>
        /// <returns>Outcome of the login and the data of the new session.</returns>
        public AuthenticationContracts.LoginData CompletePasskeyLogin(Contracts.PasskeyAssertionData assertion)
        {
            AuthenticationContracts.LoginData loginData = Execute(assertion, () => ProcessPasskeyLogin(assertion));

            return loginData;
        }

        private AuthenticationContracts.LoginData ProcessPasskeyLogin(Contracts.PasskeyAssertionData assertion)
        {
            LogicAuthentication.LoginResult logicResult =
                _passkeyLoginService.CompleteLogin(Mapping.PasskeyMapper.ToLogic(assertion));
            var loginData = new AuthenticationContracts.LoginData
            {
                Code = Mapping.EnumMapper.Map<
                    LogicAuthentication.LoginStatus,
                    AuthenticationContracts.LoginResultCode>(logicResult.Status),
                DisplayName = logicResult.DisplayName,
                FirstName = logicResult.FirstName,
                ChallengeId = logicResult.ChallengeId,
                SessionToken = string.Empty
            };

            if (logicResult.Status == LogicAuthentication.LoginStatus.LoggedIn)
            {
                loginData.SessionToken = Sessions.Start(logicResult.DisplayName);
            }

            return loginData;
        }
    }
}
