using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Lets the players find a room: the ones that wait for players and the one with a pending game.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class RoomSearchService : ServiceBase, Contracts.IRoomSearchService
    {
        private readonly LogicRooms.IRoomSearch _rooms;

        /// <summary>
        /// Initializes a new instance of the RoomSearchService class.
        /// </summary>
        /// <param name="rooms">The rules that look for rooms.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomSearchService(LogicRooms.IRoomSearch rooms, SessionAccess access)
            : base(access)
        {
            _rooms = rooms
                ?? throw new ArgumentNullException(nameof(rooms), LogMessages.RoomSearchNullDependencyMessage);
        }

        /// <summary>
        /// Gets the rooms that wait for players, public and private. The codes of the rooms are not sent.
        /// </summary>
        /// <returns>A short description of each room that waits for players.</returns>
        public List<Contracts.RoomSummary> GetRoomList()
        {
            List<Contracts.RoomSummary> rooms =
                Execute(() => Mapping.RoomMapper.ToSummaries(_rooms.GetOpenRooms()));

            return rooms;
        }

        /// <summary>
        /// Looks for a game in progress that the player of the session left and can still join again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The code of the room, or an empty string if the player has no pending game.</returns>
        public string FindPendingRoom(string sessionToken)
        {
            string roomCode = ExecuteForPlayer(sessionToken, _rooms.FindPendingRoomCode);

            return roomCode;
        }
    }
}
