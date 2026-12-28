using System.Collections.Generic;
using System.Linq;

namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using LogicAvatars = YachtDice.Server.Logic.Avatars;

    /// <summary>
    /// Converts the profile and the avatars of the logic layer into data contracts.
    /// </summary>
    internal static class PlayerMapper
    {
        /// <summary>
        /// Creates the data contract of a profile.
        /// </summary>
        /// <param name="profile">Profile of the logic layer.</param>
        /// <returns>The profile for the client.</returns>
        public static Contracts.PlayerProfile ToContract(LogicAvatars.PlayerProfile profile)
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

        /// <summary>
        /// Creates the data contracts of the avatars of the game.
        /// </summary>
        /// <param name="avatars">Avatars of the logic layer.</param>
        /// <returns>The avatars for the client.</returns>
        public static List<Contracts.UnlockableAvatar> ToContract(List<LogicAvatars.UnlockableAvatar> avatars)
        {
            return avatars.Select(avatar => ToContract(avatar)).ToList();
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
