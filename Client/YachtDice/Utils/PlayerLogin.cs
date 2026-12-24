using System;
using System.Threading.Tasks;
using YachtDice.AuthenticationServiceReference;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using PasskeyAssertionData = YachtDice.TwoFactorManagementServiceReference.PasskeyAssertionData;
using PasskeyChallengeData = YachtDice.TwoFactorManagementServiceReference.PasskeyChallengeData;
using PasskeyLoginData = YachtDice.TwoFactorManagementServiceReference.LoginData;

namespace YachtDice.Utils
{
    /// <summary>
    /// The two ways in which a player logs in: with a password or with a passkey. Each one belongs to a different
    /// service of the server, and the login window does not need to know which one.
    /// </summary>
    public sealed class PlayerLogin
    {
        private readonly AuthenticationGateway _authenticationGateway;
        private readonly TwoFactorManagementGateway _passkeyGateway;

        /// <summary>
        /// Initializes the login with the gateways of both services.
        /// </summary>
        /// <param name="authenticationGateway">Connection to the service that checks the passwords.</param>
        /// <param name="passkeyGateway">Connection to the service that checks the passkeys.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PlayerLogin(AuthenticationGateway authenticationGateway, TwoFactorManagementGateway passkeyGateway)
        {
            _authenticationGateway = authenticationGateway
                ?? throw new ArgumentNullException(nameof(authenticationGateway), LogMessages.NullDependencyMessage);
            _passkeyGateway = passkeyGateway
                ?? throw new ArgumentNullException(nameof(passkeyGateway), LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Opens the connection before the player logs in, so the first login does not wait for it.
        /// </summary>
        /// <returns>A task that finishes when the server answered.</returns>
        /// <exception cref="GatewayException">The server could not be reached.</exception>
        public async Task WarmUpAsync()
        {
            await _authenticationGateway.WarmUpAsync();
        }

        /// <summary>
        /// Logs in with a password.
        /// </summary>
        /// <param name="credentials">What the player typed and the language of the emails.</param>
        /// <returns>Outcome of the login and the data of the player.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<LoginData> LoginAsync(LoginCredentials credentials)
        {
            return await _authenticationGateway.LoginAsync(credentials);
        }

        /// <summary>
        /// Asks the server for the challenge that the passkey has to sign.
        /// </summary>
        /// <returns>The challenge, or why it was not created.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<PasskeyChallengeData> BeginPasskeyLoginAsync()
        {
            return await _passkeyGateway.BeginPasskeyLoginAsync();
        }

        /// <summary>
        /// Logs in with the answer of the passkey.
        /// </summary>
        /// <param name="assertion">Challenge signed by the passkey.</param>
        /// <returns>Outcome of the login and the data of the player.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<PasskeyLoginData> CompletePasskeyLoginAsync(PasskeyAssertionData assertion)
        {
            return await _passkeyGateway.CompletePasskeyLoginAsync(assertion);
        }
    }
}
