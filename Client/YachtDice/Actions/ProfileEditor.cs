using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Actions
{
    /// <summary>
    /// Saves the changes that a player makes to the own profile: avatar, title, flag and username.
    /// </summary>
    public sealed class ProfileEditor
    {
        private readonly PlayerGateway _playerGateway;
        private readonly AchievementGateway _achievementGateway;
        private readonly AccountGateway _accountGateway;

        /// <summary>
        /// Initializes the editor with the gateways that save the changes.
        /// </summary>
        /// <param name="playerGateway">Connection to the profiles of the players.</param>
        /// <param name="achievementGateway">Connection to the achievements and titles.</param>
        /// <param name="accountGateway">Connection to the account of the player.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public ProfileEditor(
            PlayerGateway playerGateway,
            AchievementGateway achievementGateway,
            AccountGateway accountGateway)
        {
            _playerGateway = playerGateway
                ?? throw new ArgumentNullException(nameof(playerGateway), LogMessages.NullDependencyMessage);
            _achievementGateway = achievementGateway
                ?? throw new ArgumentNullException(nameof(achievementGateway), LogMessages.NullDependencyMessage);
            _accountGateway = accountGateway
                ?? throw new ArgumentNullException(nameof(accountGateway), LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Gets every avatar of the game with the level that each one needs.
        /// </summary>
        /// <returns>The avatars, ordered by identifier.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<List<UnlockableAvatar>> GetAvatarCatalogAsync()
        {
            return await _playerGateway.GetAvatarCatalogAsync();
        }

        /// <summary>
        /// Changes the avatar of the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="avatarId">Identifier of the avatar that the player wants to use.</param>
        /// <returns>Outcome of the change.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<AvatarChangeResultCode> ChangeAvatarAsync(string sessionToken, int avatarId)
        {
            return await _playerGateway.ChangeAvatarAsync(sessionToken, avatarId);
        }

        /// <summary>
        /// Changes the flag that the player shows.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="flagCode">Code of the country, or an empty text for no flag.</param>
        /// <returns>Outcome of the change.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<FlagChangeResultCode> ChangeFlagAsync(string sessionToken, string flagCode)
        {
            return await _playerGateway.ChangeFlagAsync(sessionToken, flagCode);
        }

        /// <summary>
        /// Changes the title that the player shows.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="titleId">Identifier of the achievement that gives the title.</param>
        /// <returns>Outcome of the change.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<TitleChangeResultCode> ChangeTitleAsync(string sessionToken, int titleId)
        {
            return await _achievementGateway.ChangeTitleAsync(sessionToken, titleId);
        }

        /// <summary>
        /// Changes the username of the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="newUsername">Username that the player wants to use.</param>
        /// <returns>Outcome of the change.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<UsernameChangeResultCode> ChangeUsernameAsync(string sessionToken, string newUsername)
        {
            return await _accountGateway.ChangeUsernameAsync(sessionToken, newUsername);
        }
    }
}
