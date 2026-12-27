namespace YachtDice.Server.Logic.Authentication
{
    /// <summary>
    /// Changes the password of a player who is logged in and summarizes the security of the account.
    /// </summary>
    public interface IPasswordChangeService
    {
        /// <summary>
        /// Changes the password of a player after checking the current one.
        /// </summary>
        /// <param name="displayName">Name of the player who is logged in.</param>
        /// <param name="currentPassword">Password that the player uses now.</param>
        /// <param name="newPassword">Password that the player wants.</param>
        /// <returns>The result of the change.</returns>
        /// <exception cref="Data.Exceptions.DataAccessException">The password could not be read or saved.</exception>
        PasswordChangeStatus ChangePassword(string displayName, string currentPassword, string newPassword);

        /// <summary>
        /// Gets the last change of password of the player and the last lock of the account, if it was recent.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The summary; it says that nothing happened if the player does not exist.</returns>
        SecuritySummary GetSecuritySummary(string displayName);
    }
}
