using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the player operations of the server.
    /// </summary>
    public class PlayerGateway : GatewayBase<PlayerServiceClient, IPlayerService>
    {
        /// <summary>
        /// Gets the game statistics of a player.
        /// </summary>
        /// <param name="username">Username of the player.</param>
        /// <returns>The statistics of the player.</returns>
        public async Task<PlayerStatistics> GetStatisticsAsync(string username)
        {
            var player = new Player { Username = username };

            PlayerStatistics statistics = await ExecuteAsync(client => client.GetPlayerStatistics(player));

            return statistics;
        }

        /// <summary>
        /// Gets the leaderboard ranking entries and, when the player is not among the best ones, the own position.
        /// </summary>
        /// <param name="displayName">Name of the player who looks at the leaderboard.</param>
        /// <returns>The ranking, from the player with most points to the one with least.</returns>
        public async Task<List<LeaderboardEntry>> GetLeaderboardAsync(string displayName)
        {
            LeaderboardEntry[] entries = await ExecuteAsync(client => client.GetLeaderboard(displayName));

            return entries.ToList();
        }

        /// <summary>
        /// Gets the avatar, level and experience of a player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The profile of the player.</returns>
        public async Task<PlayerProfile> GetProfileAsync(string displayName)
        {
            PlayerProfile profile = await ExecuteAsync(client => client.GetProfile(displayName));

            return profile;
        }

        /// <summary>
        /// Gets every avatar of the game with the level that each one needs.
        /// </summary>
        /// <returns>The avatars of the catalog.</returns>
        public async Task<List<UnlockableAvatar>> GetAvatarCatalogAsync()
        {
            UnlockableAvatar[] avatars = await ExecuteAsync(client => client.GetAvatarCatalog());

            return avatars.ToList();
        }

        /// <summary>
        /// Asks the server to change the avatar of a player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="avatarId">Identifier of the avatar that the player wants to use.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<AvatarChangeResultCode> ChangeAvatarAsync(string sessionToken, int avatarId)
        {
            AvatarChangeResultCode result = await ExecuteAsync(client => client.ChangeAvatar(sessionToken, avatarId));

            return result;
        }

        /// <inheritdoc />
        public async Task<UsernameChangeResultCode> ChangeUsernameAsync(string sessionToken, string newUsername)
        {
            UsernameChangeResultCode result =
                await ExecuteAsync(client => client.ChangeUsername(sessionToken, newUsername));

            return result;
        }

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

        /// <summary>
        /// Gets the most recent games of a player, from the newest to the oldest.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The games of the player.</returns>
        public async Task<List<GameHistoryEntry>> GetGameHistoryAsync(string sessionToken, string playerName)
        {
            GameHistoryEntry[] games = await ExecuteAsync(client => client.GetGameHistory(sessionToken, playerName));

            return games.ToList();
        }

        /// <summary>
        /// Gets the scorecards of a past game.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player who asks.</param>
        /// <param name="gameId">Identifier of the game.</param>
        /// <returns>The scorecards of the registered players, or an empty list.</returns>
        public async Task<List<SavedScorecard>> GetGameScorecardsAsync(string sessionToken, int gameId)
        {
            SavedScorecard[] scorecards =
                await ExecuteAsync(client => client.GetGameScorecards(sessionToken, gameId));

            return scorecards.ToList();
        }

        /// <summary>
        /// Asks the server to change the country flag that the player shows next to the avatar.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="flagCode">Code of the country with two letters, or an empty text to remove the flag.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<FlagChangeResultCode> ChangeFlagAsync(string sessionToken, string flagCode)
        {
            FlagChangeResultCode result = await ExecuteAsync(client => client.ChangeFlag(sessionToken, flagCode));

            return result;
        }

        /// <summary>
        /// Asks the server to delete the account of the player with all its data.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Password that the player typed to confirm the deletion.</param>
        /// <returns>The outcome of the deletion.</returns>
        public async Task<AccountDeletionResultCode> DeleteAccountAsync(string sessionToken, string password)
        {
            AccountDeletionResultCode result =
                await ExecuteAsync(client => client.DeleteAccount(sessionToken, password));

            return result;
        }

        /// <inheritdoc />
        protected override GatewayErrorCode GetErrorCode(FaultException fault)
        {
            var typedFault = fault as FaultException<ServiceFault>;

            return GatewayErrorCodeParser.Parse(typedFault?.Detail.Code);
        }
    }
}