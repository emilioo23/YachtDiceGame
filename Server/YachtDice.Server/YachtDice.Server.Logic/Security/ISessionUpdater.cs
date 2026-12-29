namespace YachtDice.Server.Logic.Security
{
    /// <summary>
    /// Changes or ends the sessions of a player that already started.
    /// </summary>
    public interface ISessionUpdater
    {
        /// <summary>
        /// Keeps the sessions of a player who changed the name.
        /// </summary>
        /// <param name="currentName">Name that the player had.</param>
        /// <param name="newName">New name of the player.</param>
        void RenamePlayer(string currentName, string newName);

        /// <summary>
        /// Ends every session of a player, for example when the player logs out or deletes the account.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        void EndSessions(string playerName);
    }
}
