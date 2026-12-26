using System.Threading.Tasks;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the steps that turn on the two-step verification.
    /// </summary>
    public class TwoFactorActivationGateway
        : TwoFactorGatewayBase<TwoFactorActivationServiceClient, ITwoFactorActivationService>
    {
        /// <summary>
        /// Asks the server to send the code that confirms the activation of the two-step verification.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="culture">Culture or language code preferred by the player.</param>
        /// <returns>Outcome of the request and the data of the challenge.</returns>
        public async Task<TwoFactorActivationData> StartTwoFactorActivationAsync(string sessionToken, string culture)
        {
            TwoFactorActivationData activation =
                await ExecuteAsync(client => client.StartTwoFactorActivation(sessionToken, culture));

            return activation;
        }

        /// <summary>
        /// Sends the code entered by the player to turn on the two-step verification.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="verificationCode">Code entered by the player and the challenge of the activation.</param>
        /// <returns>Result of the validation.</returns>
        public async Task<VerificationResultCode> ConfirmActivationAsync(
            string sessionToken,
            VerificationCode verificationCode)
        {
            VerificationResultCode result =
                await ExecuteAsync(client => client.ConfirmTwoFactorActivation(sessionToken, verificationCode));

            return result;
        }

        /// <summary>
        /// Asks the server to send a new code while the player turns on the two-step verification.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="challengeId">Challenge whose code is sent again.</param>
        /// <param name="culture">Culture preferred by the player for the email.</param>
        /// <returns>Outcome of the resend attempt.</returns>
        public async Task<ResendResultCode> ResendActivationCodeAsync(
            string sessionToken,
            string challengeId,
            string culture)
        {
            var delivery = new CodeDelivery { ChallengeId = challengeId, Culture = culture };
            ResendResultCode result = await ExecuteAsync(client => client.ResendActivationCode(sessionToken, delivery));

            return result;
        }
    }
}
