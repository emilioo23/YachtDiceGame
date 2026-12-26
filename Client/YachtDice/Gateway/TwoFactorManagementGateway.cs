using System.Threading.Tasks;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the state of the two-step verification and the backup codes.
    /// </summary>
    public class TwoFactorManagementGateway
        : TwoFactorGatewayBase<TwoFactorManagementServiceClient, ITwoFactorManagementService>
    {
        /// <summary>
        /// Asks the server whether the player has the two-step verification turned on.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>True if the player must enter a code to log in.</returns>
        public async Task<bool> IsTwoFactorEnabledAsync(string sessionToken)
        {
            bool isEnabled = await ExecuteAsync(client => client.IsTwoFactorEnabled(sessionToken));

            return isEnabled;
        }

        /// <summary>
        /// Asks the server to turn off the two-step verification of the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the request.</returns>
        public async Task<TwoFactorChangeResultCode> DisableTwoFactorAsync(string sessionToken, string password)
        {
            TwoFactorChangeResultCode result =
                await ExecuteAsync(client => client.DisableTwoFactor(sessionToken, password));

            return result;
        }

        /// <summary>
        /// Asks the server to create new backup codes for the player. The codes created before stop working.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the request and the new codes.</returns>
        public async Task<BackupCodesData> CreateBackupCodesAsync(string sessionToken, string password)
        {
            BackupCodesData codesData = await ExecuteAsync(client => client.CreateBackupCodes(sessionToken, password));

            return codesData;
        }

        /// <summary>
        /// Asks the server how many backup codes the player has not used.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The number of backup codes left.</returns>
        public async Task<int> CountBackupCodesAsync(string sessionToken)
        {
            int codeCount = await ExecuteAsync(client => client.CountBackupCodes(sessionToken));

            return codeCount;
        }
    }
}
