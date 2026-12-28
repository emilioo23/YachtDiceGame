using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// A game that ended and whose result has to be saved, with how many times the server tried again.
    /// </summary>
    internal sealed class FinishedGame
    {
        /// <summary>
        /// Initializes a finished game that has not been saved.
        /// </summary>
        /// <param name="roomCode">Code of the room of the game.</param>
        /// <param name="settings">Settings of the room when the game was played.</param>
        /// <param name="snapshot">State of the game when it ended.</param>
        public FinishedGame(string roomCode, RoomSettings settings, GameSnapshot snapshot)
        {
            RoomCode = roomCode;
            Settings = settings;
            Snapshot = snapshot;
        }

        /// <summary>
        /// Gets the code of the room of the game.
        /// </summary>
        public string RoomCode { get; }

        /// <summary>
        /// Gets the settings of the room when the game was played.
        /// </summary>
        public RoomSettings Settings { get; }

        /// <summary>
        /// Gets the state of the game when it ended.
        /// </summary>
        public GameSnapshot Snapshot { get; }

        /// <summary>
        /// Gets or sets how many times the server tried to save the result again.
        /// </summary>
        public int RetryCount { get; set; }
    }
}
