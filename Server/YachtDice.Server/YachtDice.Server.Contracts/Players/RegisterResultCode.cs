using System.Runtime.Serialization;

namespace YachtDice.Server.Contracts.Players
{
    /// <summary>
    /// Outcome of a player registration, as seen by the client.
    /// </summary>
    [DataContract(Namespace = ServiceNamespaces.Contracts)]
    public enum RegisterResultCode
    {
        /// <summary>The player was registered and the verification code was sent to the email.</summary>
        [EnumMember]
        Success,

        /// <summary>At least one required field is empty.</summary>
        [EnumMember]
        MissingRequiredField,

        /// <summary>At least one field is longer than allowed.</summary>
        [EnumMember]
        FieldTooLong,

        /// <summary>The email address does not have a valid format.</summary>
        [EnumMember]
        InvalidEmail,

        /// <summary>Another player already uses the email.</summary>
        [EnumMember]
        EmailAlreadyRegistered,

        /// <summary>Another player already uses the username.</summary>
        [EnumMember]
        UsernameAlreadyTaken,

        /// <summary>The username is too short or uses characters that are not allowed.</summary>
        [EnumMember]
        InvalidUsername,

        /// <summary>The password is too short, too long or does not have a letter and a digit.</summary>
        [EnumMember]
        WeakPassword,

        /// <summary>
        /// The username contains an offensive word.
        /// </summary>
        [EnumMember]
        OffensiveUsername,

        /// <summary>The first name or the last name has digits, symbols or is too short.</summary>
        [EnumMember]
        InvalidName,

        /// <summary>The player was registered but the verification code could not be sent to the email.</summary>
        [EnumMember]
        CodeSendFailed
    }
}
