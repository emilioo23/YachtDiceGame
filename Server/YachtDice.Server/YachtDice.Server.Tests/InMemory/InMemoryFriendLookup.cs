using System;
using System.Collections.Generic;
using YachtDice.Server.Logic.Friends;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Friends that live in memory, so the tests can say who is a friend of whom without a database.
    /// </summary>
    internal sealed class InMemoryFriendLookup : IFriendLookup
    {
        private readonly Dictionary<string, int> _playerIds =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, List<string>> _friendsByPlayer =
            new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Makes the two players friends of each other.
        /// </summary>
        /// <param name="firstName">Name of the first player.</param>
        /// <param name="secondName">Name of the second player.</param>
        public void AddFriends(string firstName, string secondName)
        {
            GetOrCreateList(firstName).Add(secondName);
            GetOrCreateList(secondName).Add(firstName);
        }

        /// <summary>
        /// Gives an account identifier to a name, so the invitations of that player can be saved.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="playerId">Identifier of the account.</param>
        public void AddAccount(string displayName, int playerId)
        {
            _playerIds[displayName] = playerId;
        }

        /// <summary>
        /// Gets the names of the friends of the player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The names of the friends, or an empty list if the player has none.</returns>
        public List<string> GetFriendNames(string displayName)
        {
            return new List<string>(GetOrCreateList(displayName));
        }

        /// <summary>
        /// Finds the identifier of the account that owns a name.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The identifier, or <see cref="FriendshipService.NoPlayerId"/> if the name has no account.</returns>
        public int FindPlayerId(string displayName)
        {
            return _playerIds.TryGetValue(displayName, out int playerId) ? playerId : FriendshipService.NoPlayerId;
        }

        private List<string> GetOrCreateList(string displayName)
        {
            if (!_friendsByPlayer.TryGetValue(displayName, out List<string> friends))
            {
                friends = new List<string>();
                _friendsByPlayer[displayName] = friends;
            }

            return friends;
        }
    }
}
