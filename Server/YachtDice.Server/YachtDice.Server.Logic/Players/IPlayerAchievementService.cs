using System.Collections.Generic;
using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Tells the achievements of a player and saves the title that the player chooses among them.
    /// </summary>
    public interface IPlayerAchievementService
    {
        /// <summary>
        /// Gets every achievement with the information of whether the player has unlocked it.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The achievements, in the order in which they are shown.</returns>
        /// <exception cref="DataAccessException">The statistics could not be read.</exception>
        List<AchievementStatus> GetAchievements(string playerName);

        /// <summary>
        /// Saves the title that a player wants to show in the profile, if the player has unlocked it.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <param name="titleId">Identifier of the title.</param>
        /// <returns>The result of the change.</returns>
        /// <exception cref="DataAccessException">The title could not be saved.</exception>
        TitleChangeStatus ChangeTitle(string playerName, int titleId);
    }
}
