using System.Threading.Tasks;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the account of the player.
    /// </summary>
    public class AccountGateway : GatewayBase<AccountServiceClient, IAccountService>
    {
        /// <summary>
        /// Asks the server to change the username of the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="newUsername">Username that the player wants.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<UsernameChangeResultCode> ChangeUsernameAsync(string sessionToken, string newUsername)
        {
            UsernameChangeResultCode result =
                await ExecuteAsync(client => client.ChangeUsername(sessionToken, newUsername));

            return result;
        }

        /// <summary>
        /// Asks the server to delete the account of the player with all its data.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Password that the player typed to confirm the deletion.</param>
        /// <returns>The outcome of the deletion.</returns>
        public async Task<AccountDeletionResultCode> DeleteAccountAsync(string sessionToken, string password)
        {
            AccountDeletionResultCode result =
                await ExecuteAsync(client => client.DeleteAccount(sessionToken, password));

            return result;
        }
    }
}
