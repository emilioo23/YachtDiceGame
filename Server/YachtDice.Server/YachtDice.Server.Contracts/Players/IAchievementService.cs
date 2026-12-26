using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.Players
{
    /// <summary>
    /// Operations that show the achievements of a player and change the title that they unlock.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IAchievementService
    {
        /// <summary>
        /// Gets every achievement and whether the player has unlocked it.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The achievements, in the order in which they are shown.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<Achievement> GetAchievements(string sessionToken, string playerName);

        /// <summary>
        /// Chooses the title that the player shows in the profile. The player must have unlocked it.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="titleId">Identifier of the title.</param>
        /// <returns>The result of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        TitleChangeResultCode ChangeTitle(string sessionToken, int titleId);
    }
}
