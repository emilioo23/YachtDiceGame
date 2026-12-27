using System.Runtime.Serialization;

namespace YachtDice.Server.Contracts.Authentication
{
    /// <summary>
    /// Outcome of a request to receive a password recovery code, as seen by the client.
    /// </summary>
    [DataContract(Namespace = ServiceNamespaces.Contracts)]
    public enum PasswordResetRequestResultCode
    {
        /// <summary>
        /// The request was accepted, whether or not the email has an account and whether or not the email was sent.
        /// </summary>
        [EnumMember]
        CodeSent,

        /// <summary>The email was not written.</summary>
        [EnumMember]
        MissingRequiredField
    }
}
