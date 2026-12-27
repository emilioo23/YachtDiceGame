using System;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the data access of the avatar, the title and the flag.
    /// </summary>
    public class PlayerAvatarRepository : PlayerLookup, IPlayerAvatarRepository
    {
        private const string NoTitle = "";
        private const string NoFlagCode = "";

        /// <summary>
        /// Finds the title that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved title, or an empty text if the player never chose one.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public string FindTitle(int playerId)
        {
            string title = DatabaseOperation.Query(
                context => SelectTitle(context, playerId),
                LogMessages.TitleQueryFailedMessage);

            return title;
        }

        /// <summary>
        /// Finds the code of the country flag that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved code, or an empty text if the player never chose a flag.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public string FindFlagCode(int playerId)
        {
            string flagCode = DatabaseOperation.Query(
                context => SelectFlagCode(context, playerId),
                LogMessages.FlagQueryFailedMessage);

            return flagCode;
        }

        /// <summary>
        /// Saves the avatar that the player chose.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="avatarId">Identifier of the avatar the player will use from now on.</param>
        /// <exception cref="DataAccessException">The avatar could not be saved.</exception>
        public void SaveAvatar(int playerId, int avatarId)
        {
            DatabaseOperation.Save(
                context => ApplyAvatar(context, playerId, avatarId),
                LogMessages.AvatarUpdateFailedMessage);
        }

        private static string SelectTitle(YachtDiceContext context, int playerId)
        {
            Expression<Func<PlayerSettings, bool>> isSamePlayer = playerSettings => playerSettings.PlayerId == playerId;
            PlayerSettings settings = context.PlayerSettings.FirstOrDefault(isSamePlayer);

            return settings?.Title ?? NoTitle;
        }

        private static string SelectFlagCode(YachtDiceContext context, int playerId)
        {
            Expression<Func<PlayerSettings, bool>> isSamePlayer = playerSettings => playerSettings.PlayerId == playerId;
            PlayerSettings settings = context.PlayerSettings.FirstOrDefault(isSamePlayer);

            return settings?.FlagCode ?? NoFlagCode;
        }

        private static void ApplyAvatar(YachtDiceContext context, int playerId, int avatarId)
        {
            Expression<Func<Player, bool>> isSameId = candidate => candidate.Id == playerId;
            Player player = context.Player.FirstOrDefault(isSameId);

            if (player != null)
            {
                player.AvatarId = avatarId;
            }
        }
    }
}
