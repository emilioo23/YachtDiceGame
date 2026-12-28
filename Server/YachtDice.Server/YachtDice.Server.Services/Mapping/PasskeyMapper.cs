using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.TwoFactor;
    using LogicPasskeys = YachtDice.Server.Logic.Passkeys;

    /// <summary>
    /// Converts the passkeys of the logic layer into data contracts and the other way around.
    /// </summary>
    internal static class PasskeyMapper
    {
        /// <summary>
        /// Creates the data contract of a challenge.
        /// </summary>
        /// <param name="challenge">Challenge of the logic layer.</param>
        /// <returns>The challenge for the client.</returns>
        public static Contracts.PasskeyChallengeData ToContract(LogicPasskeys.PasskeyChallenge challenge)
        {
            var contract = new Contracts.PasskeyChallengeData
            {
                Code = EnumMapper.Map<LogicPasskeys.PasskeyStartStatus, Contracts.PasskeyStartResultCode>(
                    challenge.Status),
                ChallengeId = challenge.ChallengeId,
                Challenge = challenge.Challenge,
                UserHandle = challenge.UserHandle,
                UserName = challenge.UserName,
                ExcludedCredentialIds = challenge.ExcludedCredentialIds.ToList()
            };

            return contract;
        }

        /// <summary>
        /// Creates the data contracts of the passkeys of a player.
        /// </summary>
        /// <param name="summaries">Passkeys of the logic layer.</param>
        /// <returns>The passkeys for the client.</returns>
        public static List<Contracts.PasskeyInfoData> ToContract(IEnumerable<LogicPasskeys.PasskeySummary> summaries)
        {
            return summaries
                .Select(summary => new Contracts.PasskeyInfoData { Id = summary.Id, Name = summary.Name })
                .ToList();
        }

        /// <summary>
        /// Reads the answer of the authenticator to the creation of a passkey.
        /// </summary>
        /// <param name="attestation">Answer that the client sent.</param>
        /// <returns>The answer for the logic layer.</returns>
        /// <exception cref="ArgumentNullException">The answer is null.</exception>
        public static LogicPasskeys.PasskeyAttestation ToLogic(Contracts.PasskeyAttestationData attestation)
        {
            if (attestation == null)
            {
                throw new ArgumentNullException(nameof(attestation), LogMessages.NullAttestationMessage);
            }

            var logicAttestation = new LogicPasskeys.PasskeyAttestation
            {
                ChallengeId = attestation.ChallengeId,
                ClientDataJson = attestation.ClientDataJson,
                AttestationObject = attestation.AttestationObject,
                Transport = attestation.Transport
            };

            return logicAttestation;
        }

        /// <summary>
        /// Reads the answer of the authenticator to a login.
        /// </summary>
        /// <param name="assertion">Answer that the client sent.</param>
        /// <returns>The answer for the logic layer.</returns>
        /// <exception cref="ArgumentNullException">The answer is null.</exception>
        public static LogicPasskeys.PasskeyAssertion ToLogic(Contracts.PasskeyAssertionData assertion)
        {
            if (assertion == null)
            {
                throw new ArgumentNullException(nameof(assertion), LogMessages.NullAttestationMessage);
            }

            var logicAssertion = new LogicPasskeys.PasskeyAssertion
            {
                ChallengeId = assertion.ChallengeId,
                CredentialId = assertion.CredentialId,
                ClientDataJson = assertion.ClientDataJson,
                AuthenticatorData = assertion.AuthenticatorData,
                Signature = assertion.Signature,
                UserHandle = assertion.UserHandle
            };

            return logicAssertion;
        }
    }
}
