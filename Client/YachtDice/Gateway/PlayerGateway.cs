using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to what the other players see of a player.
    /// </summary>
    public class PlayerGateway : PlayerGatewayBase<PlayerServiceClient, IPlayerService>
    {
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
    }
}
