namespace YachtDice.Client.Logic.Authentication
{
    /// <summary>
    /// Result of checking what the player wrote to change or reset the password, before asking the server.
    /// </summary>
    public enum PasswordChangeStatus
    {
        /// <summary>Everything the player wrote can be sent to the server.</summary>
        Valid,

        /// <summary>The code does not have the expected number of digits.</summary>
        IncompleteCode,

        /// <summary>The current password was not written.</summary>
        EmptyCurrentPassword,

        /// <summary>The new password was not written.</summary>
        EmptyNewPassword,

        /// <summary>The confirmation is different from the new password.</summary>
        PasswordsDoNotMatch
    }
}
