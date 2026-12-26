using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.TwoFactor
{
    /// <summary>
    /// Operations that let a player register, see and remove passkeys.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IPasskeyManagementService
    {
        /// <summary>
        /// Gives the challenge to create a passkey for the player who is logged in.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The challenge and the data of the player for the authenticator.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        PasskeyChallengeData BeginPasskeyRegistration(string sessionToken);

        /// <summary>
        /// Checks the answer of the authenticator and saves the new passkey.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="attestation">Answer of the authenticator.</param>
        /// <returns>Outcome of the registration.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        PasskeyRegistrationResultCode CompletePasskeyRegistration(
            string sessionToken,
            PasskeyAttestationData attestation);

        /// <summary>
        /// Lists the passkeys that the player has registered.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The passkeys of the player.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<PasskeyInfoData> ListPasskeys(string sessionToken);

        /// <summary>
        /// Removes a passkey of the player after checking the password.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="passkeyId">Identifier of the passkey to remove.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the removal.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        PasskeyRemovalResultCode RemovePasskey(string sessionToken, int passkeyId, string password);
    }
}
