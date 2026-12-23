namespace YachtDice.Navigation
{
    /// <summary>
    /// Situation of the player when the connection with the server is lost. It decides which message is shown.
    /// </summary>
    public enum ConnectionLossSituation
    {
        /// <summary>The player has an account and can log in again.</summary>
        RegisteredPlayer,

        /// <summary>The player entered as a guest, so there is no account to log in with.</summary>
        Guest
    }
}
