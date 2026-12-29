using System;
using System.Collections.Generic;
using System.Linq;

namespace YachtDice.Client.Logic.Rooms
{
    /// <summary>
    /// Chooses which rows of the list of rooms the player sees, according to the kind of room and to the text
    /// that the player searches.
    /// </summary>
    public static class RoomListItemFilter
    {
        private const int EmptyLength = 0;
        private const int NotFoundIndex = -1;

        /// <summary>
        /// Keeps the rows that match the kind of room and contain the text in the name of the host. The
        /// comparison ignores the case and the spaces around the text. The order of the rows does not change.
        /// </summary>
        /// <param name="rooms">Rows of the list of rooms.</param>
        /// <param name="privacy">Kind of rooms to keep.</param>
        /// <param name="searchText">Text to look for in the name of the host. Null is taken as no text.</param>
        /// <returns>The rows that the player must see.</returns>
        public static List<RoomListItem> Apply(
            IEnumerable<RoomListItem> rooms,
            RoomPrivacyFilter privacy,
            string searchText)
        {
            string searchedName = (searchText ?? string.Empty).Trim();
            Func<RoomListItem, bool> isVisible = room =>
                MatchesPrivacy(room, privacy) && MatchesName(room, searchedName);

            return rooms
                .Where(isVisible)
                .ToList();
        }

        private static bool MatchesPrivacy(RoomListItem room, RoomPrivacyFilter privacy)
        {
            bool isPrivateWanted = privacy == RoomPrivacyFilter.Private;

            return privacy == RoomPrivacyFilter.All || room.IsPrivate == isPrivateWanted;
        }

        private static bool MatchesName(RoomListItem room, string searchedName)
        {
            bool hasNoSearch = searchedName.Length == EmptyLength;
            bool isInHostName = room.HostName.IndexOf(searchedName, StringComparison.OrdinalIgnoreCase) > NotFoundIndex;
            bool isInTitle = (room.Title ?? string.Empty).IndexOf(searchedName, StringComparison.OrdinalIgnoreCase)
                > NotFoundIndex;

            return hasNoSearch || isInHostName || isInTitle;
        }
    }
}
