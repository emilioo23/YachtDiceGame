using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Client.Logic.Players;
using YachtDice.Models;
using YachtDice.Resources;

namespace YachtDice.Mapping
{
    /// <summary>
    /// Builds the rows of the lists of friends shown in the windows.
    /// </summary>
    public static class FriendItemFactory
    {
        /// <summary>
        /// Creates the rows for the players who share the same status, ordered by name.
        /// </summary>
        /// <param name="friendNames">Names of the players.</param>
        /// <param name="presence">Status and connection that all of them share.</param>
        /// <returns>One row for each name.</returns>
        public static List<FriendItem> Create(IEnumerable<string> friendNames, FriendPresence presence)
        {
            List<FriendItem> friendItems = friendNames
                .OrderBy(friendName => friendName)
                .Select(friendName => CreateItem(friendName, presence))
                .ToList();

            return friendItems;
        }

        /// <summary>
        /// Creates the rows of the friends who are online.
        /// </summary>
        /// <param name="friends">Avatar of each friend by name.</param>
        /// <param name="onlineNames">Names of all the players who are online.</param>
        /// <returns>One row for each friend who is online, ordered by name.</returns>
        public static List<FriendItem> CreateOnline(IDictionary<string, int> friends, ICollection<string> onlineNames)
        {
            var presence = new FriendPresence(Strings.MainMenu_Friends_StatusOnline, true);
            Func<string, bool> isOnline = friendName => IsOnline(friendName, onlineNames);

            return AssignAvatars(Create(friends.Keys.Where(isOnline), presence), friends);
        }

        /// <summary>
        /// Creates the rows of the friends who are not online.
        /// </summary>
        /// <param name="friends">Avatar of each friend by name.</param>
        /// <param name="onlineNames">Names of all the players who are online.</param>
        /// <returns>One row for each friend who is offline, ordered by name.</returns>
        public static List<FriendItem> CreateOffline(IDictionary<string, int> friends, ICollection<string> onlineNames)
        {
            Func<string, bool> isNotOnline = friendName => !IsOnline(friendName, onlineNames);
            var presence = new FriendPresence(Strings.MainMenu_Friends_StatusOffline, false);

            return AssignAvatars(Create(friends.Keys.Where(isNotOnline), presence), friends);
        }

        private static List<FriendItem> AssignAvatars(List<FriendItem> friendItems, IDictionary<string, int> friends)
        {
            foreach (FriendItem friendItem in friendItems)
            {
                friendItem.AvatarId = friends[friendItem.Name];
            }

            return friendItems;
        }

        private static bool IsOnline(string friendName, ICollection<string> onlineNames)
        {
            return onlineNames.Contains(friendName, StringComparer.OrdinalIgnoreCase);
        }

        private static FriendItem CreateItem(string friendName, FriendPresence presence)
        {
            var friend = new FriendItem
            {
                Name = friendName,
                Initial = InitialLetter.From(friendName, Strings.Global_UnknownInitial),
                Status = presence.Status,
                IsOnline = presence.IsOnline
            };

            return friend;
        }
    }
}
