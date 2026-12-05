using System.ServiceModel;

namespace YachtDice.Server.Contracts.Players
{
    /// <summary>
    /// Defines the service contract for registering new players.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IPlayerRegistrationService
    {
        /// <summary>
        /// Registers a new player and sends the verification code to the email, so the player confirms it right
        /// after registering.
        /// </summary>
        /// <param name="newPlayer">Data of the player who wants to register.</param>
        /// <returns>Outcome of the registration and the challenge of the verification code.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        RegistrationData RegisterPlayer(Player newPlayer);
    }
}