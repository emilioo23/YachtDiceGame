using System.Threading.Tasks;
using YachtDice.AuthenticationServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the login with a password and a verification code.
    /// </summary>
    public class AuthenticationGateway : AuthenticationGatewayBase<AuthenticationServiceClient, IAuthenticationService>
    {
        /// <summary>
        /// Opens and closes a connection to the server so the first real call does not pay for the start-up.
        /// </summary>
        /// <returns>A task that finishes when the connection was opened.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task WarmUpAsync()
        {
            await ExecuteAsync(OpenConnection);
        }

        /// <summary>
        /// Checks the credentials and asks the server to send the verification code.
        /// </summary>
        /// <param name="credentials">Login credentials of the player.</param>
        /// <returns>Outcome and initial session data of the login attempt.</returns>
        public async Task<LoginData> LoginAsync(LoginCredentials credentials)
        {
            LoginData loginData = await ExecuteAsync(client => client.LoginPlayer(credentials));

            return loginData;
        }

        /// <summary>
        /// Validates the verification code entered by the player.
        /// </summary>
        /// <param name="email">Email address the code was sent to.</param>
        /// <param name="verificationCode">Code entered by the player and the challenge of the login session.</param>
        /// <returns>Result of the validation.</returns>
        public async Task<VerificationResultCode> VerifyCodeAsync(string email, VerificationCode verificationCode)
        {
            VerificationResultCode result =
                await ExecuteAsync(client => client.VerifyPlayerCode(email, verificationCode));

            return result;
        }

        /// <summary>
        /// Asks the server to send a new verification code.
        /// </summary>
        /// <param name="email">Email address to send the new code to.</param>
        /// <param name="challengeId">Challenge whose code is sent again.</param>
        /// <param name="culture">Culture preferred by the player for the email.</param>
        /// <returns>Outcome of the resend attempt.</returns>
        public async Task<ResendResultCode> ResendCodeAsync(
            string email,
            string challengeId,
            string culture)
        {
            var delivery = new CodeDelivery { ChallengeId = challengeId, Culture = culture };
            ResendResultCode result = await ExecuteAsync(client => client.ResendPlayerCode(email, delivery));

            return result;
        }

        private static bool OpenConnection(AuthenticationServiceClient client)
        {
            client.Open();

            return true;
        }
    }
}
