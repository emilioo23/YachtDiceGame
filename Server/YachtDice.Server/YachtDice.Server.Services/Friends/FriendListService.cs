using System;
using System.Collections.Generic;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Friends
{
    using Contracts = YachtDice.Server.Contracts.Friends;
    using LogicFriends = YachtDice.Server.Logic.Friends;

    /// <summary>
    /// Shows each player the own username and the friends.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class FriendListService : ServiceBase, Contracts.IFriendListService
    {
        private readonly LogicFriends.IFriendQueries _friendQueries;

        /// <summary>
        /// Initializes a new instance of the FriendListService class.
        /// </summary>
        /// <param name="friendQueries">The service that finds the friends of a player.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public FriendListService(LogicFriends.IFriendQueries friendQueries, SessionAccess access)
            : base(access)
        {
            _friendQueries = friendQueries
                ?? throw new ArgumentNullException(nameof(friendQueries), LogMessages.FriendListNullDependencyMessage);
        }

        /// <summary>
        /// Gets the friends of the player with the avatar that each one shows.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The avatar of each friend by name, or an empty dictionary if the player has none.</returns>
        public Dictionary<string, int> GetFriends(string sessionToken, string displayName)
        {
            Dictionary<string, int> friendAvatars = Execute(
                displayName,
                () => _friendQueries.GetFriendAvatars(ResolvePlayerName(sessionToken, displayName)));

            return friendAvatars;
        }

        /// <summary>
        /// Gets the username that other players use to send a friend request to the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The username of the player, or an empty text if the player does not exist.</returns>
        public string GetUsername(string sessionToken)
        {
            string username = ExecuteForPlayer(sessionToken, _friendQueries.GetUsername);

            return username;
        }
    }
}
