using System.ServiceModel;

namespace YachtDice.Server.Contracts.TwoFactor
{
    /// <summary>
    /// Operations that show and turn off the two-step verification and create backup codes.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface ITwoFactorManagementService
    {
        /// <summary>
        /// Indicates whether the player has the two-step verification turned on.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>True if the player must enter a code to log in.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        bool IsTwoFactorEnabled(string sessionToken);

        /// <summary>
        /// Turns off the two-step verification after checking the player's password.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the request.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        TwoFactorChangeResultCode DisableTwoFactor(string sessionToken, string password);

        /// <summary>
        /// Creates new backup codes after checking the player's password. The codes created before stop working.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the request and the new codes.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        BackupCodesData CreateBackupCodes(string sessionToken, string password);

        /// <summary>
        /// Counts the backup codes that the player has not used.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The number of backup codes left.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        int CountBackupCodes(string sessionToken);
    }
}
