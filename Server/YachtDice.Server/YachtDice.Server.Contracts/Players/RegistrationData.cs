using System.Runtime.Serialization;

namespace YachtDice.Server.Contracts.Players
{
    /// <summary>
    /// Answer of the server to the registration of a new player.
    /// </summary>
    [DataContract(Namespace = ServiceNamespaces.Contracts)]
    public class RegistrationData
    {
        /// <summary>
        /// Outcome of the registration.
        /// </summary>
        [DataMember]
        public RegisterResultCode Code { get; set; }

        /// <summary>
        /// Identifier of the challenge that the verification code sent by email answers; empty if the player was
        /// not registered.
        /// </summary>
        [DataMember]
        public string ChallengeId { get; set; }
    }
}
