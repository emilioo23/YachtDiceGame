using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations to change the profile of a player or delete the account.
    /// </summary>
    public interface IPlayerProfileRepository : IPlayerLookup
    {
        /// <summary>
        /// Saves the new username of a player, which is also the name that the other players see.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="username">New username of the player.</param>
        /// <exception cref="DataAccessException">The username could not be saved.</exception>
        void SaveUsername(int playerId, string username);

        /// <summary>
        /// Saves the title that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="title">Title to save.</param>
        /// <exception cref="DataAccessException">The title could not be saved.</exception>
        void SaveTitle(int playerId, string title);

        /// <summary>
        /// Saves the code of the country flag that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="flagCode">Code of the country, or an empty text to remove the flag.</param>
        /// <exception cref="DataAccessException">The flag could not be saved.</exception>
        void SaveFlagCode(int playerId, string flagCode);

        /// <summary>
        /// Deletes the player and everything that belongs to the player: settings, security data, friendships,
        /// invitations, scorecards and game history. The games that other players also played are kept.
        /// </summary>
        /// <param name="playerId">Identifier of the player to delete.</param>
        /// <exception cref="DataAccessException">The player could not be deleted.</exception>
        void Delete(int playerId);
    }
}
