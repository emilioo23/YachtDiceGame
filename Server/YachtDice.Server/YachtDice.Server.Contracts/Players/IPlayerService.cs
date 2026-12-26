using System.Collections.Generic;
using System.ServiceModel;

namespace YachtDice.Server.Contracts.Players
{
    /// <summary>
    /// Operations that show and change what the other players see of a player.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IPlayerService
    {
        /// <summary>
        /// Gets the avatar, level and experience of a player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The profile of the player.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        PlayerProfile GetProfile(string displayName);

        /// <summary>
        /// Gets every avatar of the game with the level that each one needs.
        /// </summary>
        /// <returns>The avatars, ordered by identifier.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<UnlockableAvatar> GetAvatarCatalog();

        /// <summary>
        /// Changes the avatar of a player. The avatar must exist and the player must have unlocked it.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="avatarId">Identifier of the avatar that the player wants to use.</param>
        /// <returns>The outcome of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        AvatarChangeResultCode ChangeAvatar(string sessionToken, int avatarId);

        /// <summary>
        /// Chooses the country flag that the player shows next to the avatar. Any country can be chosen.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="flagCode">Code of the country with two letters, or an empty text to remove the flag.</param>
        /// <returns>The result of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        FlagChangeResultCode ChangeFlag(string sessionToken, string flagCode);
    }
}
