using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Saves the country flag that a player shows in the profile.
    /// </summary>
    public interface IPlayerFlagService
    {
        /// <summary>
        /// Saves the country flag that a player wants to show next to the avatar. Any country can be chosen.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <param name="flagCode">Code of the country with two letters, or an empty text to remove the flag.</param>
        /// <returns>The result of the change.</returns>
        /// <exception cref="DataAccessException">The flag could not be saved.</exception>
        FlagChangeStatus ChangeFlag(string playerName, string flagCode);
    }
}
