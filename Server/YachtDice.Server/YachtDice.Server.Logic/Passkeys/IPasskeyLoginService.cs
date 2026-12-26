using YachtDice.Server.Logic.Authentication;

namespace YachtDice.Server.Logic.Passkeys
{
    /// <summary>
    /// Defines how a player logs in with a passkey.
    /// </summary>
    public interface IPasskeyLoginService
    {
        /// <summary>
        /// Issues the challenge to log in with a passkey. The player is not known yet.
        /// </summary>
        /// <returns>The challenge.</returns>
        PasskeyChallenge BeginLogin();

        /// <summary>
        /// Checks the answer of the authenticator and, if it is valid, completes the login.
        /// </summary>
        /// <param name="assertion">Answer of the authenticator.</param>
        /// <returns>Result of the login attempt.</returns>
        LoginResult CompleteLogin(PasskeyAssertion assertion);
    }
}
