using System.Threading.Tasks;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the login with a passkey.
    /// </summary>
    public class PasskeyLoginGateway : TwoFactorGatewayBase<PasskeyLoginServiceClient, IPasskeyLoginService>
    {
        /// <summary>
        /// Asks the server for the challenge to log in with a passkey.
        /// </summary>
        /// <returns>The challenge.</returns>
        public async Task<PasskeyChallengeData> BeginPasskeyLoginAsync()
        {
            PasskeyChallengeData challenge = await ExecuteAsync(client => client.BeginPasskeyLogin());

            return challenge;
        }

        /// <summary>
        /// Sends the answer of the authenticator to log in.
        /// </summary>
        /// <param name="assertion">Answer of the authenticator.</param>
        /// <returns>Outcome of the login and the data of the new session.</returns>
        public async Task<LoginData> CompletePasskeyLoginAsync(PasskeyAssertionData assertion)
        {
            LoginData loginData = await ExecuteAsync(client => client.CompletePasskeyLogin(assertion));

            return loginData;
        }
    }
}
