using System;
using System.Collections.Generic;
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

        /// <summary>
        /// Gets every achievement and whether the player has unlocked it.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The achievements, in the order in which they are shown.</returns>
        public List<Contracts.Achievement> GetAchievements(string sessionToken, string playerName)
        {
            List<Contracts.Achievement> achievements =
                Execute(playerName, () => LoadAchievements(ResolvePlayerName(sessionToken, playerName)));

            return achievements;
        }

        /// <summary>
        /// Chooses the title that the player shows in the profile. The player must have unlocked it.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="titleId">Identifier of the title.</param>
        /// <returns>The result of the change.</returns>
        public Contracts.TitleChangeResultCode ChangeTitle(string sessionToken, int titleId)
        {
            Contracts.TitleChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => SaveTitle(playerName, titleId));

            return result;
        }

        private List<Contracts.Achievement> LoadAchievements(string playerName)
        {
            return Mapping.PlayerMapper.ToContract(_achievementService.GetAchievements(playerName));
        }

        private Contracts.TitleChangeResultCode SaveTitle(string playerName, int titleId)
        {
            LogicPlayers.TitleChangeStatus status = _achievementService.ChangeTitle(playerName, titleId);

            return Mapping.EnumMapper.Map<LogicPlayers.TitleChangeStatus, Contracts.TitleChangeResultCode>(status);
        }
    }
}
