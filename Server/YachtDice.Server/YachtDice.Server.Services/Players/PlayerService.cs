using System;
using System.Collections.Generic;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Players
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using LogicAvatars = YachtDice.Server.Logic.Avatars;
    using LogicPlayers = YachtDice.Server.Logic.Players;

    /// <summary>
    /// Shows and changes what the other players see of a player: avatar, level and flag.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class PlayerService : ServiceBase, Contracts.IPlayerService
    {
        private readonly LogicAvatars.IAvatarService _avatarService;
        private readonly LogicPlayers.IPlayerFlagService _flagService;

        /// <summary>
        /// Initializes a new instance of the PlayerService class.
        /// </summary>
        /// <param name="avatarService">Logic that tells which avatars a player has unlocked.</param>
        /// <param name="flagService">Logic that saves the flag of a player.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PlayerService(
            LogicAvatars.IAvatarService avatarService,
            LogicPlayers.IPlayerFlagService flagService,
            SessionAccess access)
            : base(access)
        {
            _avatarService = avatarService
                ?? throw new ArgumentNullException(nameof(avatarService), LogMessages.PlayerNullDependencyMessage);
            _flagService = flagService
                ?? throw new ArgumentNullException(nameof(flagService), LogMessages.PlayerNullDependencyMessage);
        }

        /// <summary>
        /// Gets the avatar, level and experience of a player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The profile of the player.</returns>
        public Contracts.PlayerProfile GetProfile(string displayName)
        {
            Contracts.PlayerProfile profile = Execute(displayName, () => LoadProfile(displayName));

            return profile;
        }

        /// <summary>
        /// Gets every avatar of the game with the level that each one needs.
        /// </summary>
        /// <returns>The avatars, ordered by identifier.</returns>
        public List<Contracts.UnlockableAvatar> GetAvatarCatalog()
        {
            List<Contracts.UnlockableAvatar> catalog = Execute(LoadCatalog);

            return catalog;
        }

        /// <summary>
        /// Changes the avatar of a player. The avatar must exist and the player must have unlocked it.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="avatarId">Identifier of the avatar that the player wants to use.</param>
        /// <returns>The outcome of the change.</returns>
        public Contracts.AvatarChangeResultCode ChangeAvatar(string sessionToken, int avatarId)
        {
            Contracts.AvatarChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => SaveAvatar(playerName, avatarId));

            return result;
        }

        /// <summary>
        /// Chooses the country flag that the player shows next to the avatar. Any country can be chosen.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="flagCode">Code of the country with two letters, or an empty text to remove the flag.</param>
        /// <returns>The result of the change.</returns>
        public Contracts.FlagChangeResultCode ChangeFlag(string sessionToken, string flagCode)
        {
            Contracts.FlagChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => SaveFlag(playerName, flagCode));

            return result;
        }

        private List<Contracts.UnlockableAvatar> LoadCatalog()
        {
            List<LogicAvatars.UnlockableAvatar> avatars = _avatarService.GetAll();

            return Mapping.PlayerMapper.ToContract(avatars);
        }

        private Contracts.PlayerProfile LoadProfile(string displayName)
        {
            LogicAvatars.PlayerProfile profile = _avatarService.GetProfile(displayName);

            return Mapping.PlayerMapper.ToContract(profile);
        }

        private Contracts.AvatarChangeResultCode SaveAvatar(string displayName, int avatarId)
        {
            LogicAvatars.AvatarChangeStatus status = _avatarService.ChangeAvatar(displayName, avatarId);

            return Mapping.EnumMapper.Map<LogicAvatars.AvatarChangeStatus, Contracts.AvatarChangeResultCode>(status);
        }

        private Contracts.FlagChangeResultCode SaveFlag(string playerName, string flagCode)
        {
            LogicPlayers.FlagChangeStatus status = _flagService.ChangeFlag(playerName, flagCode);

            return Mapping.EnumMapper.Map<LogicPlayers.FlagChangeStatus, Contracts.FlagChangeResultCode>(status);
        }
    }
}
