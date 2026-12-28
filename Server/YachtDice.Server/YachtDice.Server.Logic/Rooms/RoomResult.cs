using System.Collections.Generic;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Outcome of an operation on a room and the state of the room after it.
    /// </summary>
    public class RoomResult
    {
        private RoomResult(RoomStatus status, RoomDetails room, string playerId)
        {
            Status = status;
            Room = room;
            PlayerId = playerId;
        }

        /// <summary>
        /// Gets the outcome of the operation.
        /// </summary>
        public RoomStatus Status { get; }

        /// <summary>
        /// Gets the state of the room after the operation. It is empty if the operation failed.
        /// </summary>
        public RoomDetails Room { get; }

        /// <summary>
        /// Gets a value indicating whether the host of the room changed because the host left it.
        /// </summary>
        public bool HasHostChanged { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the player came back to a game in progress after leaving it.
        /// </summary>
        public bool HasReturned { get; private set; }

        /// <summary>
        /// Gets the identifier that the server gave to the player who entered the room. It is empty if the
        /// operation did not put a player inside a room.
        /// </summary>
        public string PlayerId { get; }

        /// <summary>
        /// Gets the players who were left out of the game because they never confirmed that they were ready.
        /// </summary>
        public IReadOnlyList<string> LeftOutPlayerIds { get; private set; } = new List<string>();

        /// <summary>
        /// Creates the result of an operation that could not be done.
        /// </summary>
        /// <param name="status">Reason why the operation failed.</param>
        /// <returns>A result with an empty room.</returns>
        public static RoomResult CreateFailed(RoomStatus status)
        {
            return new RoomResult(status, RoomDetails.CreateEmpty(), string.Empty);
        }

        /// <summary>
        /// Creates the result of a change: the state of the room if it was made or only why it was not made.
        /// </summary>
        /// <param name="status">Outcome of the change.</param>
        /// <param name="room">Room where the change happened.</param>
        /// <returns>The result.</returns>
        internal static RoomResult Create(RoomStatus status, GameRoom room)
        {
            RoomResult result;

            if (status == RoomStatus.Success)
            {
                result = CreateSucceeded(room.ToDetails());
            }
            else
            {
                result = CreateFailed(status);
            }

            return result;
        }

        /// <summary>
        /// Creates the result of an operation that was done and did not put a player inside a room.
        /// </summary>
        /// <param name="room">State of the room after the operation.</param>
        /// <returns>A successful result.</returns>
        public static RoomResult CreateSucceeded(RoomDetails room)
        {
            return new RoomResult(RoomStatus.Success, room, string.Empty);
        }

        /// <summary>
        /// Creates the result of a player who left a room.
        /// </summary>
        /// <param name="room">State of the room after the player left.</param>
        /// <param name="hasHostChanged">True if the player was the host and another player is the host now.</param>
        /// <returns>A successful result that tells whether the host changed.</returns>
        public static RoomResult CreateLeft(RoomDetails room, bool hasHostChanged)
        {
            var leftResult = new RoomResult(RoomStatus.Success, room, string.Empty) { HasHostChanged = hasHostChanged };

            return leftResult;
        }

        /// <summary>
        /// Creates the result of a player who entered a room.
        /// </summary>
        /// <param name="room">State of the room after the player entered.</param>
        /// <param name="playerId">Identifier that the server gave to the player.</param>
        /// <returns>A successful result that carries the identifier of the player.</returns>
        public static RoomResult CreateEntered(RoomDetails room, string playerId)
        {
            return new RoomResult(RoomStatus.Success, room, playerId);
        }

        /// <summary>
        /// Creates the result of a game that started, with the players who were left out.
        /// </summary>
        /// <param name="room">State of the room with the game started.</param>
        /// <param name="leftOutPlayerIds">Players who were left out because they were not ready.</param>
        /// <returns>The result.</returns>
        public static RoomResult CreateStarted(RoomDetails room, IReadOnlyList<string> leftOutPlayerIds)
        {
            var startedResult = new RoomResult(RoomStatus.Success, room, string.Empty)
            {
                LeftOutPlayerIds = leftOutPlayerIds
            };

            return startedResult;
        }

        /// <summary>
        /// Creates the result of a player who came back to a game in progress.
        /// </summary>
        /// <param name="room">State of the room after the player came back.</param>
        /// <param name="playerId">Identifier that the player had before leaving.</param>
        /// <returns>A successful result that carries the identifier of the player.</returns>
        public static RoomResult CreateReturned(RoomDetails room, string playerId)
        {
            var returnedResult = new RoomResult(RoomStatus.Success, room, playerId) { HasReturned = true };

            return returnedResult;
        }
    }
}
