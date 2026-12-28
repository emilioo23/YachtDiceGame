using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Players
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using LogicPlayers = YachtDice.Server.Logic.Players;

    /// <summary>
    /// Shows the achievements of a player and changes the title that they unlock.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class AchievementService : ServiceBase, Contracts.IAchievementService
    {
        private readonly LogicPlayers.IPlayerAchievementService _achievementService;

        /// <summary>
        /// Initializes a new instance of the AchievementService class.
        /// </summary>
        /// <param name="achievementService">Logic that gives the achievements of a player and sets the title.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public AchievementService(LogicPlayers.IPlayerAchievementService achievementService, SessionAccess access)
            : base(access)
        {
            _achievementService = achievementService
                ?? throw new ArgumentNullException(nameof(achievementService),
                    LogMessages.AchievementNullDependencyMessage);
        }

        /// <inheritdoc />
        public List<Contracts.Achievement> GetAchievements(string sessionToken, string playerName)
        {
            List<Contracts.Achievement> achievements =
                Execute(playerName, () => ProcessAchievements(ResolvePlayerName(sessionToken, playerName)));

            return achievements;
        }

        /// <inheritdoc />
        public Contracts.TitleChangeResultCode ChangeTitle(string sessionToken, int titleId)
        {
            Contracts.TitleChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessTitleChange(playerName, titleId));

            return result;
        }

        private List<Contracts.Achievement> ProcessAchievements(string playerName)
        {
            List<LogicPlayers.AchievementStatus> achievements = _achievementService.GetAchievements(playerName);

            return achievements.Select(ToAchievementContract).ToList();
        }

        private Contracts.TitleChangeResultCode ProcessTitleChange(string playerName, int titleId)
        {
            LogicPlayers.TitleChangeStatus status = _achievementService.ChangeTitle(playerName, titleId);

            return Mapping.EnumMapper.Map<LogicPlayers.TitleChangeStatus, Contracts.TitleChangeResultCode>(status);
        }

        private static Contracts.Achievement ToAchievementContract(LogicPlayers.AchievementStatus achievement)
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
