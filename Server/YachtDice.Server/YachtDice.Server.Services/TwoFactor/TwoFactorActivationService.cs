using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.TwoFactor
{
    using Contracts = YachtDice.Server.Contracts.TwoFactor;
    using LogicTwoFactor = YachtDice.Server.Logic.TwoFactor;

    /// <summary>
    /// Turns on the two-step verification after the player proves that the email works.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class TwoFactorActivationService : ServiceBase, Contracts.ITwoFactorActivationService
    {
        private readonly LogicTwoFactor.ITwoFactorActivationService _activationService;

        /// <summary>
        /// Initializes a new instance of the TwoFactorActivationService class.
        /// </summary>
        /// <param name="activationService">The service that sends and checks the codes of the activation.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public TwoFactorActivationService(
            LogicTwoFactor.ITwoFactorActivationService activationService,
            SessionAccess access)
            : base(access)
        {
            _activationService = activationService
                ?? throw new ArgumentNullException(nameof(activationService),
                    LogMessages.TwoFactorActivationNullDependencyMessage);
        }

        /// <summary>
        /// Starts turning on the two-step verification by sending a code to the player's email.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="culture">Culture or language code preferred by the player.</param>
        /// <returns>Outcome of the request and the data of the challenge.</returns>
        public Contracts.TwoFactorActivationData StartTwoFactorActivation(string sessionToken, string culture)
        {
            Contracts.TwoFactorActivationData activation =
                ExecuteForPlayer(sessionToken, playerName => ProcessActivationStart(playerName, culture));

            return activation;
        }

        /// <summary>
        /// Checks the code entered by the player and, if correct, turns on the two-step verification.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="verificationCode">Code entered by the player and the challenge of the activation.</param>
        /// <returns>Result of the validation.</returns>
        public Contracts.VerificationResultCode ConfirmTwoFactorActivation(
            string sessionToken,
            Contracts.VerificationCode verificationCode)
        {
            Contracts.VerificationResultCode result = ExecuteForPlayer(
                sessionToken,
                playerName => ProcessActivationConfirmation(playerName, verificationCode));

            return result;
        }

        /// <summary>
        /// Sends a new code while the player is turning on the two-step verification.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="delivery">Challenge of the activation and culture preferred by the player.</param>
        /// <returns>Outcome of the resend attempt.</returns>
        public Contracts.ResendResultCode ResendActivationCode(string sessionToken, Contracts.CodeDelivery delivery)
        {
            Contracts.ResendResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessActivationResend(playerName, delivery));

            return result;
        }

        private Contracts.TwoFactorActivationData ProcessActivationStart(string displayName, string culture)
        {
            LogicTwoFactor.TwoFactorActivationResult logicResult =
                _activationService.StartActivation(displayName, Mapping.CultureParser.Parse(culture));

            var activation = new Contracts.TwoFactorActivationData
            {
                Code = Mapping.EnumMapper.Map<
                    LogicTwoFactor.TwoFactorActivationStatus,
                    Contracts.TwoFactorActivationResultCode>(logicResult.Status),
                ChallengeId = logicResult.ChallengeId,
                MaskedEmail = logicResult.MaskedEmail
            };

            return activation;
        }

        private Contracts.VerificationResultCode ProcessActivationConfirmation(
            string displayName,
            Contracts.VerificationCode verificationCode)
        {
            var logicCode = new LogicTwoFactor.VerificationCode
            {
                Code = verificationCode.Code,
                ChallengeId = verificationCode.ChallengeId
            };

            LogicTwoFactor.TwoFactorValidationStatus logicResult =
                _activationService.ConfirmActivation(displayName, logicCode);

            return Mapping.EnumMapper.Map<LogicTwoFactor.TwoFactorValidationStatus, Contracts.VerificationResultCode>(
                logicResult);
        }

        private Contracts.ResendResultCode ProcessActivationResend(
            string displayName,
            Contracts.CodeDelivery delivery)
        {
            var logicDelivery = new LogicTwoFactor.CodeDelivery
            {
                ChallengeId = delivery.ChallengeId,
                CultureName = delivery.Culture
            };

            LogicTwoFactor.ResendCodeStatus logicResult =
                _activationService.ResendActivationCode(displayName, logicDelivery);

            return Mapping.EnumMapper.Map<LogicTwoFactor.ResendCodeStatus, Contracts.ResendResultCode>(logicResult);
        }
    }
}
