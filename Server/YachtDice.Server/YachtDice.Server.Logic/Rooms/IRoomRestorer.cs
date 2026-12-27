using YachtDice.Server.Logic.Game;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Puts back the rooms of the games that were in progress when the server stopped.
    /// </summary>
    public interface IRoomRestorer
    {
        /// <summary>
        /// Puts back the room of a game saved before the server stopped, with the same code. Every player who did
        /// not lose starts absent, so the menu offers each one to go back to the game. The method gives each saved
        /// player the identifier that the room and the game use.
        /// </summary>
        /// <param name="savedGame">Saved game.</param>
        /// <param name="details">State of the restored room; the details of an empty room if it was not
        /// restored.</param>
        /// <returns>True if the room was restored; false if a room with that code already exists.</returns>
        /// <exception cref="System.ArgumentNullException">The saved game is null.</exception>
        bool TryRestoreRoom(GameSnapshot savedGame, out RoomDetails details);
    }
}
