using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Changes the username of a player or deletes the account.
    /// </summary>
    public interface IPlayerAccountService
    {
        /// <summary>
        /// Changes the username of a player, with the same rules that the registration uses.
        /// </summary>
        /// <param name="currentName">Name that the player uses now.</param>
        /// <param name="newUsername">Username that the player wants.</param>
        /// <returns>The result of the change.</returns>
        /// <exception cref="DataAccessException">The new username could not be saved.</exception>
        UsernameChangeStatus ChangeUsername(string currentName, string newUsername);

        /// <summary>
        /// Deletes the account of a player with all its data: profile, security settings, friendships, scorecards
        /// and game history. It cannot be undone.
        /// </summary>
        /// <param name="playerName">Name of the player whose account is deleted.</param>
        /// <param name="password">Password that the player typed to confirm the deletion.</param>
        /// <returns>The result of the deletion.</returns>
        /// <exception cref="DataAccessException">The account could not be deleted.</exception>
        AccountDeletionStatus DeleteAccount(string playerName, string password);
    }
}
