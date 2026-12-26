using System.ServiceModel;

namespace YachtDice.Server.Contracts.TwoFactor
{
    /// <summary>
    /// Operations that change the password and show the last changes of security.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IAccountSecurityService
    {
        /// <summary>
        /// Changes the password of the player who is logged in.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="change">Current password and new password.</param>
        /// <returns>The result of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        PasswordChangeResultCode ChangePassword(string sessionToken, PasswordChange change);

        /// <summary>
        /// Gets the last change of password of the player and the last lock of the account, if it was recent.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The summary of the security of the account.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        SecuritySummary GetSecuritySummary(string sessionToken);
    }
}
