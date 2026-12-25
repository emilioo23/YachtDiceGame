namespace YachtDice.Client.Logic.Authentication
{
    /// <summary>
    /// Fields that the player must fill to log in or to create an account.
    /// </summary>
    public enum AccountField
    {
        /// <summary>No field; every field has text.</summary>
        None,

        /// <summary>Email or username used to log in.</summary>
        Identifier,

        /// <summary>First name of the player.</summary>
        FirstName,

        /// <summary>Last name of the player.</summary>
        LastName,

        /// <summary>Username of the new account.</summary>
        Username,

        /// <summary>Email of the new account.</summary>
        Email,

        /// <summary>Password of the account.</summary>
        Password
    }
}
