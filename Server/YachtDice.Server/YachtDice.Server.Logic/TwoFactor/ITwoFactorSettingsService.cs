namespace YachtDice.Server.Logic.TwoFactor
{
    /// <summary>
    /// Defines how a player sees and turns off the two-step verification and gets backup codes.
    /// </summary>
    public interface ITwoFactorSettingsService
    {
        /// <summary>
        /// Indicates whether the player has the two-step verification turned on.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>True if the player must enter a code to log in.</returns>
        bool IsEnabled(string displayName);

        /// <summary>
        /// Turns the verification off after checking the player's password.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the request.</returns>
        TwoFactorChangeStatus Disable(string displayName, string password);

        /// <summary>
        /// Creates new backup codes after checking the player's password. The codes created before stop working.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the request and the new codes.</returns>
        BackupCodeCreation CreateBackupCodes(string displayName, string password);

        /// <summary>
        /// Counts the backup codes that the player has not used.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The number of backup codes left; zero if the player does not exist.</returns>
        int CountBackupCodes(string displayName);
    }
}
