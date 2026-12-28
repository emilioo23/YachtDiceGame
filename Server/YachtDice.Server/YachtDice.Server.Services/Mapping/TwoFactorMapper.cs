namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.TwoFactor;
    using LogicAuth = YachtDice.Server.Logic.Authentication;
    using LogicTwoFactor = YachtDice.Server.Logic.TwoFactor;

    /// <summary>
    /// Converts the codes and the options of the two-step verification between the client and the logic layer.
    /// </summary>
    internal static class TwoFactorMapper
    {
        /// <summary>
        /// Reads the code that a player wrote.
        /// </summary>
        /// <param name="verificationCode">Code sent by the client.</param>
        /// <returns>The code for the logic layer.</returns>
        public static LogicTwoFactor.VerificationCode ToLogic(Contracts.VerificationCode verificationCode)
        {
            var logicCode = new LogicTwoFactor.VerificationCode
            {
                Code = verificationCode.Code,
                ChallengeId = verificationCode.ChallengeId
            };

            return logicCode;
        }

        /// <summary>
        /// Reads the request to send a code again.
        /// </summary>
        /// <param name="delivery">Request sent by the client.</param>
        /// <returns>The request for the logic layer, without the name of its owner.</returns>
        public static LogicTwoFactor.CodeDelivery ToLogic(Contracts.CodeDelivery delivery)
        {
            var logicDelivery = new LogicTwoFactor.CodeDelivery
            {
                ChallengeId = delivery.ChallengeId,
                CultureName = delivery.Culture
            };

            return logicDelivery;
        }

        /// <summary>
        /// Converts the outcome of checking a code into the code that is sent to the client.
        /// </summary>
        /// <param name="status">Outcome of the logic layer.</param>
        /// <returns>The code of the outcome.</returns>
        public static Contracts.VerificationResultCode ToResultCode(LogicTwoFactor.TwoFactorValidationStatus status)
        {
            return EnumMapper.Map<LogicTwoFactor.TwoFactorValidationStatus, Contracts.VerificationResultCode>(status);
        }

        /// <summary>
        /// Converts the outcome of sending a code again into the code that is sent to the client.
        /// </summary>
        /// <param name="status">Outcome of the logic layer.</param>
        /// <returns>The code of the outcome.</returns>
        public static Contracts.ResendResultCode ToResultCode(LogicTwoFactor.ResendCodeStatus status)
        {
            return EnumMapper.Map<LogicTwoFactor.ResendCodeStatus, Contracts.ResendResultCode>(status);
        }

        /// <summary>
        /// Creates the data contract of the start of the activation.
        /// </summary>
        /// <param name="activation">Result of the logic layer.</param>
        /// <returns>The activation for the client.</returns>
        public static Contracts.TwoFactorActivationData ToContract(LogicTwoFactor.TwoFactorActivationResult activation)
        {
            var contract = new Contracts.TwoFactorActivationData
            {
                Code = EnumMapper.Map<
                    LogicTwoFactor.TwoFactorActivationStatus,
                    Contracts.TwoFactorActivationResultCode>(activation.Status),
                ChallengeId = activation.ChallengeId,
                MaskedEmail = activation.MaskedEmail
            };

            return contract;
        }

        /// <summary>
        /// Creates the data contract of the new backup codes.
        /// </summary>
        /// <param name="creation">Result of the logic layer.</param>
        /// <returns>The backup codes for the client.</returns>
        public static Contracts.BackupCodesData ToContract(LogicTwoFactor.BackupCodeCreation creation)
        {
            var contract = new Contracts.BackupCodesData
            {
                Code = EnumMapper.Map<LogicTwoFactor.BackupCodeCreationStatus, Contracts.BackupCodesResultCode>(
                    creation.Status),
                Codes = creation.Codes
            };

            return contract;
        }

        /// <summary>
        /// Creates the data contract of the last changes of security of an account.
        /// </summary>
        /// <param name="summary">Summary of the logic layer.</param>
        /// <returns>The summary for the client.</returns>
        public static Contracts.SecuritySummary ToContract(LogicAuth.SecuritySummary summary)
        {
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
    }
}