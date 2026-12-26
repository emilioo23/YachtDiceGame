using System.ServiceModel;

namespace YachtDice.Server.Contracts.TwoFactor
{
    /// <summary>
    /// Operations that let a player log in with a passkey.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IPasskeyLoginService
    {
        /// <summary>
        /// Gives the challenge to log in with a passkey. The player is not known yet, so no session is needed.
        /// </summary>
        /// <returns>The challenge.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        PasskeyChallengeData BeginPasskeyLogin();

        /// <summary>
        /// Checks the answer of the authenticator and, if it is valid, logs the player in.
        /// </summary>
        /// <param name="assertion">Answer of the authenticator.</param>
        /// <returns>Outcome of the login and the data of the new session.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        Authentication.LoginData CompletePasskeyLogin(PasskeyAssertionData assertion);
    }
}
