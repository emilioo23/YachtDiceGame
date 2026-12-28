using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Authentication
{
    using Contracts = YachtDice.Server.Contracts.Authentication;
    using LogicAuth = YachtDice.Server.Logic.Authentication;
    using LogicTwoFactor = YachtDice.Server.Logic.TwoFactor;
    using TwoFactorContracts = YachtDice.Server.Contracts.TwoFactor;

    /// <summary>
    /// Logs a player in with the password and, if the account asks for it, a verification code.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class AuthenticationService : ServiceBase, Contracts.IAuthenticationService
    {
        private readonly LogicAuth.ILoginService _loginService;
        private readonly LogicAuth.IVerificationService _verificationService;

        /// <summary>
        /// Initializes a new instance of the AuthenticationService class.
        /// </summary>
        /// <param name="loginService">The service that checks the credentials.</param>
        /// <param name="verificationService">The service that checks and resends the verification codes.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public AuthenticationService(
            LogicAuth.ILoginService loginService,
            LogicAuth.IVerificationService verificationService,
            SessionAccess access)
            : base(access)
        {
            _loginService = loginService
                ?? throw new ArgumentNullException(nameof(loginService),
                    LogMessages.AuthenticationNullDependencyMessage);
            _verificationService = verificationService
                ?? throw new ArgumentNullException(nameof(verificationService),
                    LogMessages.AuthenticationNullDependencyMessage);
        }

        /// <summary>
        /// Checks the credentials and, if correct, sends a verification code.
        /// </summary>
        /// <param name="credentials">Login credentials of the player.</param>
        /// <returns>Outcome and initial session data of the login attempt.</returns>
        public Contracts.LoginData LoginPlayer(Contracts.LoginCredentials credentials)
        {
            Contracts.LoginData loginData = Execute(credentials, () => ProcessLogin(credentials));

            return loginData;
        }

        /// <summary>
        /// Validates the verification code entered by the player.
        /// </summary>
        /// <param name="email">Email address the code was sent to.</param>
        /// <param name="verificationCode">Code entered by the player and the challenge of the login session.</param>
        /// <returns>Result of the validation.</returns>
        public TwoFactorContracts.VerificationResultCode VerifyPlayerCode(
            string email,
            TwoFactorContracts.VerificationCode verificationCode)
        {
            TwoFactorContracts.VerificationResultCode result =
                Execute(verificationCode, () => ProcessCodeVerification(email, verificationCode));

            return result;
        }

        /// <summary>
        /// Resends a verification code to the player's email address.
        /// </summary>
        /// <param name="email">Email address to send the new code to.</param>
        /// <param name="delivery">Challenge of the login session and culture preferred by the player.</param>
        /// <returns>Outcome of the resend attempt.</returns>
        public TwoFactorContracts.ResendResultCode ResendPlayerCode(
            string email,
            TwoFactorContracts.CodeDelivery delivery)
        {
            TwoFactorContracts.ResendResultCode result =
                Execute(delivery, () => ProcessCodeResend(email, delivery));

            return result;
        }

        private Contracts.LoginData ProcessLogin(Contracts.LoginCredentials credentials)
        {
            LogicAuth.LoginResult logicResult =
                _loginService.LoginPlayer(Mapping.LoginMapper.ToLogic(credentials));
            string sessionToken = StartSession(logicResult);

            return Mapping.LoginMapper.ToContract(logicResult, sessionToken);
        }

        private string StartSession(LogicAuth.LoginResult logicResult)
        {
            string sessionToken = string.Empty;

            if (logicResult.Status == LogicAuth.LoginStatus.LoggedIn)
            {
                sessionToken = Sessions.Start(logicResult.DisplayName);
            }
            else if (logicResult.Status == LogicAuth.LoginStatus.VerificationCodeSent)
            {
                sessionToken = Sessions.StartPending(logicResult.DisplayName, logicResult.ChallengeId);
            }

            return sessionToken;
        }

        private TwoFactorContracts.VerificationResultCode ProcessCodeVerification(
            string email,
            TwoFactorContracts.VerificationCode verificationCode)
        {
            LogicTwoFactor.TwoFactorValidationStatus logicResult =
                _verificationService.VerifyPlayerCode(email, Mapping.TwoFactorMapper.ToLogic(verificationCode));

            if (logicResult == LogicTwoFactor.TwoFactorValidationStatus.Valid)
            {
                Sessions.Activate(verificationCode.ChallengeId);
            }

            return Mapping.TwoFactorMapper.ToResultCode(logicResult);
        }

        private TwoFactorContracts.ResendResultCode ProcessCodeResend(
            string email,
            TwoFactorContracts.CodeDelivery delivery)
        {
            Sessions.TryGetPendingPlayerName(delivery.ChallengeId, out string ownerName);

            LogicTwoFactor.CodeDelivery logicDelivery = Mapping.TwoFactorMapper.ToLogic(delivery);

            logicDelivery.OwnerName = ownerName;

            LogicTwoFactor.ResendCodeStatus logicResult =
                _verificationService.ResendPlayerCode(email, logicDelivery);

            return Mapping.TwoFactorMapper.ToResultCode(logicResult);
        }
    }
}
