using System;
using System.Collections.Generic;
using YachtDice.Server.Logic.Avatars;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Avatar lookup that keeps the avatars in memory, so the tests do not need a database.
    /// </summary>
    internal sealed class InMemoryAvatarLookup : IAvatarLookup
    {
        private readonly Dictionary<string, int> _avatars =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, int> _levels =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Saves the avatar that a player uses.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="avatarId">Identifier of the avatar.</param>
        public void SetAvatar(string displayName, int avatarId)
        {
            _avatars[displayName] = avatarId;
        }

        /// <summary>
        /// Saves the level that a player has.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="level">Level of the player.</param>
        public void SetLevel(string displayName, int level)
        {
            _levels[displayName] = level;
        }

        /// <summary>
        /// Gets the level that was saved for a player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The level of the player, or zero if none was saved.</returns>
        public int GetLevel(string displayName)
        {
            _levels.TryGetValue(displayName, out int level);

            return level;
        }

        /// <summary>
        /// Gets the avatar that was saved for a player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The identifier of the avatar, or the default avatar if none was saved.</returns>
        public int GetAvatarId(string displayName)
        {
            int avatarId;

            if (!_avatars.TryGetValue(displayName, out avatarId))
            {
                avatarId = AvatarService.DefaultAvatarId;
            }

            return avatarId;
        }
    }
}
