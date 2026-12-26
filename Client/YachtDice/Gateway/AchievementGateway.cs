using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the achievements and titles of a player.
    /// </summary>
    public class AchievementGateway : PlayerGatewayBase<AchievementServiceClient, IAchievementService>
    {
        /// <summary>
        /// Gets every achievement and whether the player has unlocked it.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The achievements, in the order in which they are shown.</returns>
        public async Task<List<Achievement>> GetAchievementsAsync(string sessionToken, string playerName)
        {
            Achievement[] achievements =
                await ExecuteAsync(client => client.GetAchievements(sessionToken, playerName));

            return achievements.ToList();
        }

        /// <summary>
        /// Asks the server to change the title that the player shows in the profile.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="titleId">Identifier of the title.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<TitleChangeResultCode> ChangeTitleAsync(string sessionToken, int titleId)
        {
            TitleChangeResultCode result = await ExecuteAsync(client => client.ChangeTitle(sessionToken, titleId));

            return result;
        }
    }
}
