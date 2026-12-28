using System;
using YachtDice.Resources;
using YachtDice.RoomServiceReference;

namespace YachtDice.Messages
{
    /// <summary>
    /// Writes the sentence that describes an expulsion from the point of view of the player who reads it.
    /// </summary>
    public static class KickHistoryTexts
    {
        /// <summary>
        /// Describes an expulsion: the player either expelled someone or was expelled by someone.
        /// </summary>
        /// <param name="kickHistoryEntry">Expulsion that the server sent.</param>
        /// <param name="ownName">Name of the player who reads the history.</param>
        /// <returns>The sentence in the language of the player.</returns>
        public static string Describe(KickHistoryEntry kickHistoryEntry, string ownName)
        {
            bool isOwnExpulsion = string.Equals(kickHistoryEntry.HostName, ownName, StringComparison.OrdinalIgnoreCase);
            string description;

            if (isOwnExpulsion)
            {
                description = string.Format(
                    Strings.History_KickedByYouFormat,
                    kickHistoryEntry.TargetName,
                    kickHistoryEntry.RoomCode);
            }
            else
            {
                description = string.Format(
                    Strings.History_KickedYouFormat,
                    kickHistoryEntry.HostName,
                    kickHistoryEntry.RoomCode);
            }

            return description;
        }
    }
}
