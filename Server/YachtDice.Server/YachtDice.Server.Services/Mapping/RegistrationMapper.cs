namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using Data = YachtDice.Server.Data;
    using LogicAuth = YachtDice.Server.Logic.Authentication;

    /// <summary>
    /// Converts the data of a new account between the client and the logic layer.
    /// </summary>
    internal static class RegistrationMapper
    {
        /// <summary>
        /// Creates the account that will be saved. The password is not copied, because it is saved protected.
        /// </summary>
        /// <param name="player">Data that the player wrote.</param>
        /// <returns>The new account.</returns>
        public static Data.Player ToEntity(Contracts.Player player)
        {
            var entity = new Data.Player
            {
                FirstName = player.FirstName,
                LastName = player.LastName,
                Username = player.Username,
                Email = player.Email
            };

            return entity;
        }

        /// <summary>
        /// Creates the answer to a registration that was rejected.
        /// </summary>
        /// <param name="registrationResult">Reason of the logic layer.</param>
        /// <returns>The answer for the client, without a challenge.</returns>
        public static Contracts.RegistrationData ToContract(LogicAuth.RegistrationResult registrationResult)
        {
            var contract = new Contracts.RegistrationData
            {
                Code = EnumMapper.Map<LogicAuth.RegistrationResult, Contracts.RegisterResultCode>(
                    registrationResult),
                ChallengeId = string.Empty
            };

            return contract;
        }

        /// <summary>
        /// Creates the answer to a registration that waits for the verification code.
        /// </summary>
        /// <param name="verification">Verification that the logic layer started.</param>
        /// <returns>The answer for the client.</returns>
        public static Contracts.RegistrationData ToContract(LogicAuth.RegistrationVerification verification)
        {
            var contract = new Contracts.RegistrationData
            {
                Code = verification.IsCodeSent
                    ? Contracts.RegisterResultCode.Success
                    : Contracts.RegisterResultCode.CodeSendFailed,
                ChallengeId = verification.ChallengeId
            };

            return contract;
        }
    }
}