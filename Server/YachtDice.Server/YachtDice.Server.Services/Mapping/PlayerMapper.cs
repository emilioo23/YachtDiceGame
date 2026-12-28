using System.Collections.Generic;
using System.Linq;

namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using LogicAvatars = YachtDice.Server.Logic.Avatars;
    using LogicPlayers = YachtDice.Server.Logic.Players;

    /// <summary>
    /// Converts the profile, the avatars and the achievements of the logic layer into data contracts.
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

        /// <summary>
        /// Creates the data contracts of the achievements of a player.
        /// </summary>
        /// <param name="achievements">Achievements of the logic layer.</param>
        /// <returns>The achievements for the client.</returns>
        public static List<Contracts.Achievement> ToContract(List<LogicPlayers.AchievementStatus> achievements)
        {
            return achievements.Select(ToContract).ToList();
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

        private static Contracts.Achievement ToContract(LogicPlayers.AchievementStatus achievement)
        {
            var contract = new Contracts.Achievement
            {
                Id = achievement.Id,
                IsUnlocked = achievement.IsUnlocked,
                HasTitle = achievement.HasTitle
            };

            return contract;
        }
    }
}