using System.Threading.Tasks;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the passkeys of a player who is logged in.
    /// </summary>
    public class PasskeyManagementGateway
        : TwoFactorGatewayBase<PasskeyManagementServiceClient, IPasskeyManagementService>
    {
        /// <summary>
        /// Asks the server for the challenge to create a passkey for the player who is logged in.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The challenge and the data of the player for the authenticator.</returns>
        public async Task<PasskeyChallengeData> BeginPasskeyRegistrationAsync(string sessionToken)
        {
            PasskeyChallengeData challenge = await ExecuteAsync(
                client => client.BeginPasskeyRegistration(sessionToken));

            return challenge;
        }

        /// <summary>
        /// Sends the new passkey that the authenticator created.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="attestation">Answer of the authenticator.</param>
        /// <returns>Outcome of the registration.</returns>
        public async Task<PasskeyRegistrationResultCode> CompletePasskeyRegistrationAsync(
            string sessionToken,
            PasskeyAttestationData attestation)
        {
            PasskeyRegistrationResultCode result =
                await ExecuteAsync(client => client.CompletePasskeyRegistration(sessionToken, attestation));

            return result;
        }

        /// <summary>
        /// Asks the server for the passkeys that the player has.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The passkeys of the player.</returns>
        public async Task<PasskeyInfoData[]> ListPasskeysAsync(string sessionToken)
        {
            PasskeyInfoData[] passkeys = await ExecuteAsync(client => client.ListPasskeys(sessionToken));

            return passkeys;
        }

        /// <summary>
        /// Asks the server to remove a passkey of the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="passkeyId">Identifier of the passkey to remove.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the removal.</returns>
        public async Task<PasskeyRemovalResultCode> RemovePasskeyAsync(
            string sessionToken,
            int passkeyId,
            string password)
        {
            PasskeyRemovalResultCode result =
                await ExecuteAsync(client => client.RemovePasskey(sessionToken, passkeyId, password));

            return result;
        }
    }
}
