using System.Runtime.Serialization;

namespace YachtDice.Server.Contracts.Authentication
{
    /// <summary>
    /// Outcome of the first step of the login, as seen by the client.
    /// </summary>
    [DataContract(Namespace = ServiceNamespaces.Contracts)]
    public enum LoginResultCode
    {
        /// <summary>The credentials are correct and the verification code was sent.</summary>
        [EnumMember]
        VerificationCodeSent,

        /// <summary>The email or the password was not provided.</summary>
        [EnumMember]
        MissingRequiredField,

        /// <summary>The email or the password is incorrect.</summary>
        [EnumMember]
        InvalidCredentials,

        /// <summary>The email is longer than the maximum that an account can have.</summary>
        [EnumMember]
        InvalidEmail,

        /// <summary>The two-step verification is locked because of too many failed attempts.</summary>
        [EnumMember]
        VerificationLocked,

        /// <summary>The credentials are correct but the verification code could not be sent.</summary>
        [EnumMember]
        CodeSendFailed,

        /// <summary>The credentials are correct and the player has no two-step verification.</summary>
        [EnumMember]
        LoggedIn,

        /// <summary>Three wrong passwords in a row locked the account for five minutes.</summary>
        [EnumMember]
        TemporarilyLocked,

        /// <summary>Ten wrong passwords in the same day locked the account for twenty-four hours.</summary>
        [EnumMember]
        LockedForTheDay,

        /// <summary>Several different players reported the player, so the account is suspended for a day.</summary>
        [EnumMember]
        SuspendedByReports,

        /// <summary>The passkey is not valid, or the challenge expired.</summary>
        [EnumMember]
        InvalidPasskey
    }
}
