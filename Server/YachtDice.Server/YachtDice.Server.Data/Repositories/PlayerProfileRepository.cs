using System;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the data access that changes the profile of a player.
    /// </summary>
    public class PlayerProfileRepository : PlayerLookup, IPlayerProfileRepository
    {
        private readonly AccountEraser _accountEraser = new AccountEraser();

        /// <summary>
        /// Saves the new username of the player and the moment when it was changed.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="username">New username of the player.</param>
        /// <exception cref="DataAccessException">The username could not be saved.</exception>
        public void SaveUsername(int playerId, string username)
        {
            DatabaseOperation.Save(
                context => ApplyUsername(context, playerId, username),
                LogMessages.UsernameUpdateFailedMessage);
        }

        /// <summary>
        /// Saves the title that the player chose, creating the settings of the player when they do not exist.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="title">Title to save.</param>
        /// <exception cref="DataAccessException">The title could not be saved.</exception>
        public void SaveTitle(int playerId, string title)
        {
            DatabaseOperation.Save(
                context => ApplyTitle(context, playerId, title),
                LogMessages.TitleUpdateFailedMessage);
        }

        /// <summary>
        /// Saves the code of the country flag that the player chose, creating the settings when they do not exist.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="flagCode">Code of the country, or an empty text to remove the flag.</param>
        /// <exception cref="DataAccessException">The flag could not be saved.</exception>
        public void SaveFlagCode(int playerId, string flagCode)
        {
            DatabaseOperation.Save(
                context => ApplyFlagCode(context, playerId, flagCode),
                LogMessages.FlagUpdateFailedMessage);
        }

        /// <summary>
        /// Deletes the player and everything that belongs to the player, in a single transaction.
        /// </summary>
        /// <param name="playerId">Identifier of the player to delete.</param>
        /// <exception cref="DataAccessException">The player could not be deleted.</exception>
        public void Delete(int playerId)
        {
            DatabaseOperation.Save(context => _accountEraser.Erase(context, playerId),
                LogMessages.PlayerDeleteFailedMessage);
        }

        private static void ApplyUsername(YachtDiceContext context, int playerId, string username)
        {
            Expression<Func<Player, bool>> isSameId = candidate => candidate.Id == playerId;
            Player player = context.Player.FirstOrDefault(isSameId);

            if (player != null)
            {
                player.Username = username;
                player.DisplayName = username;
                player.LastUserChange = DateTime.UtcNow;
            }
        }

        private static void ApplyTitle(YachtDiceContext context, int playerId, string title)
        {
            GetOrCreateSettings(context, playerId).Title = title;
        }

        private static void ApplyFlagCode(YachtDiceContext context, int playerId, string flagCode)
        {
            GetOrCreateSettings(context, playerId).FlagCode = flagCode;
        }

        private static PlayerSettings GetOrCreateSettings(YachtDiceContext context, int playerId)
        {
            Expression<Func<PlayerSettings, bool>> isSamePlayer = playerSettings => playerSettings.PlayerId == playerId;
            PlayerSettings settings = context.PlayerSettings.FirstOrDefault(isSamePlayer);

            if (settings == null)
            {
                settings = new PlayerSettings { PlayerId = playerId };
                context.PlayerSettings.Add(settings);
            }

            return settings;
        }
    }
}
