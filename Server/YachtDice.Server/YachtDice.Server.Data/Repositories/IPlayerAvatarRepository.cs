using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations for what the other players see next to the name: avatar, title and flag.
    /// </summary>
    public interface IPlayerAvatarRepository : IPlayerLookup
    {
        /// <summary>
        /// Finds the title that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved title, or an empty text if the player never chose one.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        string FindTitle(int playerId);

        /// <summary>
        /// Finds the code of the country flag that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved code, or an empty text if the player never chose a flag.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        string FindFlagCode(int playerId);

        /// <summary>
        /// Saves the avatar that the player chose.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="avatarId">Identifier of the avatar the player will use from now on.</param>
        void SaveAvatar(int playerId, int avatarId);
    }
}
