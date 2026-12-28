using System.Runtime.Serialization;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Error that the server sends. Every service reference generates its own copy of this type, so the client
    /// reads all of them with this one.
    /// </summary>
    [DataContract(Name = "ServiceFault", Namespace = "urn:yachtdice:contracts")]
    public class ServerFault
    {
        /// <summary>
        /// Gets or sets the name of the error code, which is the same as in <see cref="GatewayErrorCode"/>.
        /// </summary>
        [DataMember]
        public string Code { get; set; }
    }
}
