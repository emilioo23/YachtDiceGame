using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations for the state of the account and its two-step verification.
    /// </summary>
    public interface IPlayerStateRepository : IPlayerLookup
    {
        /// <summary>
        /// Indicates whether the player has the two-step verification turned on.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>True if the player has an active two-step verification.</returns>
        bool HasTwoFactorEnabled(int playerId);

        /// <summary>
        /// Turns the two-step verification of the player on or off.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="isEnabled">True to turn it on, false to turn it off.</param>
        void SaveTwoFactorEnabled(int playerId, bool isEnabled);

        /// <summary>
        /// Saves the state of the account of a player, for example when the player confirms the email.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="playerState">New state of the account.</param>
        /// <exception cref="DataAccessException">The state could not be saved.</exception>
        void SaveState(int playerId, string playerState);
    }
}
