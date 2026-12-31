using System.Threading.Tasks;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the password of the account and its last changes.
    /// </summary>
    public class AccountSecurityGateway : GatewayBase<AccountSecurityServiceClient, IAccountSecurityService>
    {
        /// <summary>
        /// Asks the server to change the password of the player who is logged in.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="passwordChange">Current password and new password.</param>
        /// <returns>Outcome of the request.</returns>
        public async Task<PasswordChangeResultCode> ChangePasswordAsync(
            string sessionToken,
            PasswordChange passwordChange)
        {
            PasswordChangeResultCode result =
                await ExecuteAsync(client => client.ChangePassword(sessionToken, passwordChange));

            return result;
        }

        /// <summary>
        /// Asks the server for the last change of password and the last lock of the account.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The summary of the security of the account.</returns>
        public async Task<SecuritySummary> GetSecuritySummaryAsync(string sessionToken)
        {
            SecuritySummary summary = await ExecuteAsync(client => client.GetSecuritySummary(sessionToken));

            return summary;
        }
    }
}
