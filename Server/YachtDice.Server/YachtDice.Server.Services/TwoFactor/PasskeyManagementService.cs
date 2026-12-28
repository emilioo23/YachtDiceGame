using System;
using System.Collections.Generic;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.TwoFactor
{
    using Contracts = YachtDice.Server.Contracts.TwoFactor;
    using LogicPasskeys = YachtDice.Server.Logic.Passkeys;

    /// <summary>
    /// Registers, lists and removes the passkeys of a player who is logged in.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class PasskeyManagementService : ServiceBase, Contracts.IPasskeyManagementService
    {
        private readonly LogicPasskeys.IPasskeyService _passkeyService;

        /// <summary>
        /// Initializes a new instance of the PasskeyManagementService class.
        /// </summary>
        /// <param name="passkeyService">The service that applies the rules of the passkeys.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PasskeyManagementService(LogicPasskeys.IPasskeyService passkeyService, SessionAccess access)
            : base(access)
        {
            _passkeyService = passkeyService
                ?? throw new ArgumentNullException(nameof(passkeyService),
                    LogMessages.PasskeyManagementNullDependencyMessage);
        }

        /// <summary>
        /// Gives the challenge to create a passkey for the player who is logged in.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The challenge and the data of the player for the authenticator.</returns>
        public Contracts.PasskeyChallengeData BeginPasskeyRegistration(string sessionToken)
        {
            Contracts.PasskeyChallengeData challenge = ExecuteForPlayer(
                sessionToken,
                playerName => Mapping.PasskeyMapper.ToContract(_passkeyService.BeginRegistration(playerName)));

            return challenge;
        }

        /// <summary>
        /// Checks the answer of the authenticator and saves the new passkey.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="attestation">Answer of the authenticator.</param>
        /// <returns>Outcome of the registration.</returns>
        public Contracts.PasskeyRegistrationResultCode CompletePasskeyRegistration(
            string sessionToken,
            Contracts.PasskeyAttestationData attestation)
        {
            Contracts.PasskeyRegistrationResultCode result = ExecuteForPlayer(
                sessionToken,
                playerName => ProcessPasskeyRegistration(playerName, attestation));

            return result;
        }

        /// <summary>
        /// Lists the passkeys that the player has registered.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The passkeys of the player.</returns>
        public List<Contracts.PasskeyInfoData> ListPasskeys(string sessionToken)
        {
            List<Contracts.PasskeyInfoData> passkeys = ExecuteForPlayer(
                sessionToken,
                playerName => Mapping.PasskeyMapper.ToContract(_passkeyService.ListPasskeys(playerName)));

            return passkeys;
        }

        /// <summary>
        /// Removes a passkey of the player after checking the password.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="passkeyId">Identifier of the passkey to remove.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the removal.</returns>
        public Contracts.PasskeyRemovalResultCode RemovePasskey(string sessionToken, int passkeyId, string password)
        {
            Contracts.PasskeyRemovalResultCode result = ExecuteForPlayer(
                sessionToken,
                playerName => Mapping.EnumMapper.Map<
                    LogicPasskeys.PasskeyRemovalStatus,
                    Contracts.PasskeyRemovalResultCode>(
                    _passkeyService.RemovePasskey(playerName, passkeyId, password)));

            return result;
        }

        private Contracts.PasskeyRegistrationResultCode ProcessPasskeyRegistration(
            string displayName,
            Contracts.PasskeyAttestationData attestation)
        {
            LogicPasskeys.PasskeyRegistrationStatus status =
                _passkeyService.CompleteRegistration(displayName, Mapping.PasskeyMapper.ToLogic(attestation));

            return Mapping.EnumMapper.Map<
                LogicPasskeys.PasskeyRegistrationStatus,
                Contracts.PasskeyRegistrationResultCode>(status);
        }
    }
}
