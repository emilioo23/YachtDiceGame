using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services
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
        private readonly LogicAvatars.AvatarService _avatarService;
        private readonly LogicPlayers.ProfileService _profileService;

        /// <summary>
        /// Initializes a new instance of the PlayerService class.
        /// </summary>
        /// <param name="avatarService">Logic that tells which avatars a player has unlocked.</param>
        /// <param name="profileService">Logic that builds and changes the profile of the players.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PlayerService(
            LogicAvatars.AvatarService avatarService,
            LogicPlayers.ProfileService profileService,
            SessionAccess access)
            : base(access)
        {
            _avatarService = avatarService
                ?? throw new ArgumentNullException(nameof(avatarService), LogMessages.PlayerNullDependencyMessage);
            _profileService = profileService
                ?? throw new ArgumentNullException(nameof(profileService), LogMessages.PlayerNullDependencyMessage);
        }

        /// <summary>
        /// Gets the avatar, level and experience of a player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The profile of the player.</returns>
        public Contracts.PlayerProfile GetProfile(string displayName)
        {
            Contracts.PlayerProfile profile = Execute(displayName, () => ProcessProfile(displayName));

            return profile;
        }

        /// <summary>
        /// Gets every avatar of the game with the level that each one needs.
        /// </summary>
        /// <returns>The avatars, ordered by identifier.</returns>
        public List<Contracts.UnlockableAvatar> GetAvatarCatalog()
        {
            List<Contracts.UnlockableAvatar> catalog = Execute(ProcessCatalog);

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
                ExecuteForPlayer(sessionToken, playerName => ProcessAvatarChange(playerName, avatarId));

            return result;
        }

        /// <inheritdoc />
        public Contracts.FlagChangeResultCode ChangeFlag(string sessionToken, string flagCode)
        {
            Contracts.FlagChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessFlagChange(playerName, flagCode));

            return result;
        }

        private static List<Contracts.UnlockableAvatar> ProcessCatalog()
        {
            return ToContracts(LogicAvatars.AvatarService.GetAll());
        }

        private Contracts.PlayerProfile ProcessProfile(string displayName)
        {
            LogicAvatars.PlayerProfile profile = _avatarService.GetProfile(displayName);

            return ToContract(profile);
        }

        private Contracts.AvatarChangeResultCode ProcessAvatarChange(string displayName, int avatarId)
        {
            LogicAvatars.AvatarChangeStatus status = _avatarService.ChangeAvatar(displayName, avatarId);

            return ToResultCode(status);
        }

        private Contracts.FlagChangeResultCode ProcessFlagChange(string playerName, string flagCode)
        {
            LogicPlayers.FlagChangeStatus status = _profileService.ChangeFlag(playerName, flagCode);

            return Mapping.EnumMapper.Map<LogicPlayers.FlagChangeStatus, Contracts.FlagChangeResultCode>(status);
        }

        private static Contracts.PlayerProfile ToContract(LogicAvatars.PlayerProfile profile)
        {
            var contract = new Contracts.PlayerProfile
            {
                AvatarId = profile.AvatarId,
                Level = profile.Level,
                Experience = profile.Experience,
                LevelStartExperience = profile.LevelStartExperience,
                NextLevelExperience = profile.NextLevelExperience,
                TitleId = profile.TitleId,
                FlagCode = profile.FlagCode
            };

            return contract;
        }

        private static List<Contracts.UnlockableAvatar> ToContracts(List<LogicAvatars.UnlockableAvatar> avatars)
        {
            Func<LogicAvatars.UnlockableAvatar, Contracts.UnlockableAvatar> createUnlockableAvatar = ToContract;
            List<Contracts.UnlockableAvatar> contracts = avatars
                .Select(createUnlockableAvatar)
                .ToList();

            return contracts;
        }

        private static Contracts.AvatarChangeResultCode ToResultCode(LogicAvatars.AvatarChangeStatus status)
        {
            return Mapping.EnumMapper.Map<LogicAvatars.AvatarChangeStatus, Contracts.AvatarChangeResultCode>(status);
        }

        private static Contracts.UnlockableAvatar ToContract(LogicAvatars.UnlockableAvatar avatar)
        {
            var contract = new Contracts.UnlockableAvatar
            {
                Id = avatar.Id,
                RequiredLevel = avatar.RequiredLevel
            };

            return contract;
        }
    }
}
