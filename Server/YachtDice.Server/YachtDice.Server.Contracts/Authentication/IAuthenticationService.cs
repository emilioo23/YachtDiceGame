using System.ServiceModel;
using YachtDice.Server.Contracts.TwoFactor;

namespace YachtDice.Server.Contracts.Authentication
{
    /// <summary>
    /// Operations that let a player log in with a password and a verification code.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IAuthenticationService
    {
        /// <summary>
        /// Checks the credentials and, if correct, sends a verification code.
        /// </summary>
        /// <param name="credentials">Login credentials of the player.</param>
        /// <returns>Outcome and initial session data of the login attempt.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        LoginData LoginPlayer(LoginCredentials credentials);

        /// <summary>
        /// Validates the verification code entered by the player.
        /// </summary>
        /// <param name="email">Email address the code was sent to.</param>
        /// <param name="verificationCode">Code entered by the player and the challenge of the login session.</param>
        /// <returns>Result of the validation.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        VerificationResultCode VerifyPlayerCode(string email, VerificationCode verificationCode);

        /// <summary>
        /// Resends a verification code to the player's email address.
        /// </summary>
        /// <param name="email">Email address to send the new code to.</param>
        /// <param name="delivery">Challenge of the login session and culture preferred by the player.</param>
        /// <returns>Outcome of the resend attempt.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        ResendResultCode ResendPlayerCode(string email, CodeDelivery delivery);
    }
}
