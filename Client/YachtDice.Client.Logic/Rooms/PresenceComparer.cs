using System;
using System.Collections.Generic;
using System.Linq;

namespace YachtDice.Client.Logic.Rooms
{
    /// <summary>
    /// Compares who was inside a match before and after a change of the room, to tell the player who left and
    /// who came back.
    /// </summary>
    public static class PresenceComparer
    {
        /// <summary>
        /// Finds the players who were inside before and are not inside now.
        /// </summary>
        /// <param name="previousPlayers">Players inside the room before the change.</param>
        /// <param name="currentPlayers">Players inside the room after the change.</param>
        /// <returns>The players who left, in the order they had.</returns>
        public static List<GameParticipant> FindDeparted(
            IEnumerable<GameParticipant> previousPlayers,
            IEnumerable<GameParticipant> currentPlayers)
        {
            return FindMissing(previousPlayers, currentPlayers);
        }

        /// <summary>
        /// Finds the players who are inside now and were not inside before.
        /// </summary>
        /// <param name="previousPlayers">Players inside the room before the change.</param>
        /// <param name="currentPlayers">Players inside the room after the change.</param>
        /// <returns>The players who arrived, in the order they have.</returns>
        public static List<GameParticipant> FindArrived(
            IEnumerable<GameParticipant> previousPlayers,
            IEnumerable<GameParticipant> currentPlayers)
        {
            return FindMissing(currentPlayers, previousPlayers);
        }

        private static List<GameParticipant> FindMissing(
            IEnumerable<GameParticipant> players,
            IEnumerable<GameParticipant> referencePlayers)
        {
            var referenceIds = new HashSet<string>(
                referencePlayers.Select(player => player.Id),
                StringComparer.Ordinal);
            Func<GameParticipant, bool> isMissingFromReference = player => !referenceIds.Contains(player.Id);

            return players.Where(isMissingFromReference).ToList();
        }
    }
}
