using System.ServiceModel;

namespace YachtDice.Server.Contracts.Players
{
    /// <summary>
    /// Operations that change the username of an account or delete it.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IAccountService
    {
        /// <summary>
        /// Changes the username of a player after checking that the new one is valid and free.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="newUsername">Username that the player wants.</param>
        /// <returns>The result of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        UsernameChangeResultCode ChangeUsername(string sessionToken, string newUsername);

        /// <summary>
        /// Deletes the account of a player with all its data. It cannot be undone.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Password that the player typed to confirm the deletion.</param>
        /// <returns>The result of the deletion.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        AccountDeletionResultCode DeleteAccount(string sessionToken, string password);
    }
}
