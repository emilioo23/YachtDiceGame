using System.Threading.Tasks;
using YachtDice.AuthenticationServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the recovery of a forgotten password.
    /// </summary>
    public class PasswordRecoveryGateway
        : GatewayBase<PasswordRecoveryServiceClient, IPasswordRecoveryService>
    {
        /// <summary>
        /// Asks the server to send a password recovery code to the email of the account.
        /// </summary>
        /// <param name="email">Email of the account to recover.</param>
        /// <param name="culture">Culture or language code preferred by the player.</param>
        /// <returns>Outcome of the request.</returns>
        public async Task<PasswordResetRequestResultCode> RequestPasswordResetAsync(string email, string culture)
        {
            PasswordResetRequestResultCode result =
                await ExecuteAsync(client => client.RequestPasswordReset(email, culture));

            return result;
        }

        /// <summary>
        /// Sends the recovery code and the new password so the server changes the password of the account.
        /// </summary>
        /// <param name="resetData">Email, code and new password written by the player.</param>
        /// <returns>Outcome of the confirmation.</returns>
        public async Task<PasswordResetResultCode> ConfirmPasswordResetAsync(PasswordResetData resetData)
        {
            PasswordResetResultCode result = await ExecuteAsync(client => client.ConfirmPasswordReset(resetData));

            return result;
        }
    }
}
