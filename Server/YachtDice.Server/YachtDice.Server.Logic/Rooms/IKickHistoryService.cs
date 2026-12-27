using System.Collections.Generic;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Saves the expulsions of the rooms and reads the ones where a player took part.
    /// </summary>
    public interface IKickHistoryService
    {
        /// <summary>
        /// Saves an expulsion if both players have an account.
        /// </summary>
        /// <param name="roomCode">Code of the room where it happened.</param>
        /// <param name="hostName">Name of the host who expelled the player.</param>
        /// <param name="targetName">Name of the player who was expelled.</param>
        /// <returns>True if the expulsion was saved; false if one of them is a guest.</returns>
        bool Record(string roomCode, string hostName, string targetName);

        /// <summary>
        /// Gets the latest expulsions where the player was the host or the expelled player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The expulsions from the newest to the oldest, or an empty list if there is none.</returns>
        List<KickHistoryEntry> GetHistory(string displayName);
    }
}
