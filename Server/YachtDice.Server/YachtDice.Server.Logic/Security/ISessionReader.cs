namespace YachtDice.Server.Logic.Security
{
    /// <summary>
    /// Reads the sessions of the players, for who only needs to know who calls.
    /// </summary>
    public interface ISessionReader
    {
        /// <summary>
        /// Finds the player of a session that works.
        /// </summary>
        /// <param name="sessionToken">Token that the client sent.</param>
        /// <param name="playerName">Name of the player, when the session works.</param>
        /// <returns>True if the token belongs to a session that works.</returns>
        bool TryGetPlayerName(string sessionToken, out string playerName);

        /// <summary>
        /// Tells whether a token belonged to a session that ended because the same player logged in again.
        /// </summary>
        /// <param name="sessionToken">Token that the client sent.</param>
        /// <returns>True if a later login of the same player replaced the session of the token.</returns>
        bool WasReplaced(string sessionToken);
    }
}
