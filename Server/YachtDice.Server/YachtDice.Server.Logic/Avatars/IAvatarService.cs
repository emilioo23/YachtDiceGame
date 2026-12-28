using System.Collections.Generic;

namespace YachtDice.Server.Logic.Avatars
{
    /// <summary>
    /// Reads the profile of a player, lists the avatars of the game and changes the avatar of a player.
    /// </summary>
    public interface IAvatarService
    {
        /// <summary>
        /// Gets the avatar, level and experience of a player, with the experience where the level starts and
        /// where the next one starts.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The profile; a profile with the default values if the player does not exist.</returns>
        PlayerProfile GetProfile(string displayName);

        /// <summary>
        /// Gets every avatar of the game, ordered by identifier.
        /// </summary>
        /// <returns>A copy of the list of avatars.</returns>
        List<UnlockableAvatar> GetAll();

        /// <summary>
        /// Changes the avatar of a player, only if the avatar exists and the player has unlocked it.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="avatarId">Identifier of the avatar that the player wants.</param>
        /// <returns>The result of the change.</returns>
        AvatarChangeStatus ChangeAvatar(string displayName, int avatarId);
    }
}
