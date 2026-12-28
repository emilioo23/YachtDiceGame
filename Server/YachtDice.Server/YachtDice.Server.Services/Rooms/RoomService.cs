using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Lets the players create rooms, enter them and leave them, and notices when one loses the connection.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Reentrant)]
    public class RoomService : ServiceBase, Contracts.IRoomService
    {
        private readonly RoomMembership _membership;

        /// <summary>
        /// Initializes a new instance of the RoomService class.
        /// </summary>
        /// <param name="membership">Puts the players inside the rooms and takes them out.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomService(RoomMembership membership, SessionAccess access)
            : base(access)
        {
            _membership = membership
                ?? throw new ArgumentNullException(nameof(membership), LogMessages.RoomServiceNullDependencyMessage);
        }

        /// <summary>
        /// Creates a room with a new code and puts the player inside as its host.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name that the player who creates the room wants to show.</param>
        /// <returns>The identifier of the player and the state of the new room.</returns>
        public Contracts.CreateRoomResult CreateRoom(string sessionToken, string displayName)
        {
            Contracts.CreateRoomResult result =
                Execute(displayName, () => ProcessCreation(ClaimPlayerName(sessionToken, displayName)));

            return result;
        }

        /// <summary>
        /// Puts the player inside the room that has the code, if it exists and has space. If another player of
        /// the room already shows the name, the server adds a number to it.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name that the player who enters wants to show.</param>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>Whether the player entered, the identifier of the player and the state of the room.</returns>
        public Contracts.JoinRoomResult JoinRoom(string sessionToken, string displayName, string roomCode)
        {
            Contracts.JoinRoomResult result = Execute(
                displayName,
                () => FinishJoin(_membership.Join(roomCode, ClaimPlayerName(sessionToken, displayName))));

            return result;
        }

        /// <summary>
        /// Puts the player inside a room of the list. A private room also needs its code.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name that the player who enters wants to show.</param>
        /// <param name="roomAccess">Room of the list that the player wants to enter and its code.</param>
        /// <returns>Whether the player entered, the identifier of the player and the state of the room.</returns>
        public Contracts.JoinRoomResult JoinListedRoom(
            string sessionToken,
            string displayName,
            Contracts.RoomAccess roomAccess)
        {
            Contracts.JoinRoomResult result = Execute(
                roomAccess,
                () => ProcessJoinListed(ClaimPlayerName(sessionToken, displayName), roomAccess));

            return result;
        }

        /// <summary>
        /// Takes the player out of the room. If the player was the host, the next player becomes the host. If
        /// the game already started, the player can come back later. If the room stays empty it disappears.
        /// </summary>
        /// <param name="member">Room and identifier of the player who leaves.</param>
        public void LeaveRoom(Contracts.RoomMember member)
        {
            LogicRooms.RoomMember leaving = Mapping.RoomMapper.ToLogic(member);

            Execute(member, () => ProcessLeave(leaving));
        }

        private static string Describe(string logFormat, params string[] values)
        {
            return string.Format(CultureInfo.InvariantCulture, logFormat, values);
        }

        private Contracts.CreateRoomResult ProcessCreation(string displayName)
        {
            LogicRooms.RoomResult result = _membership.Create(displayName);

            Subscribe(new LogicRooms.RoomMember(result.Room.Code, result.PlayerId));
            LogInfo(Describe(LogMessages.CreatedLogFormat, DescribePlayer(displayName), result.Room.Id));

            return Mapping.RoomMapper.ToCreateResult(result);
        }

        private Contracts.JoinRoomResult FinishJoin(LogicRooms.RoomResult result)
        {
            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                var member = new LogicRooms.RoomMember(result.Room.Code, result.PlayerId);

                Subscribe(member);
                LogInfo(Describe(LogMessages.JoinedLogFormat, DescribeMember(member), result.Room.Id));
                _membership.AnnounceEntry(result);
            }

            return Mapping.RoomMapper.ToJoinResult(result);
        }

        private Contracts.JoinRoomResult ProcessJoinListed(string displayName, Contracts.RoomAccess roomAccess)
        {
            LogicRooms.RoomResult result = _membership.JoinListed(displayName, Mapping.RoomMapper.ToLogic(roomAccess));

            return FinishJoin(result);
        }

        private string ClaimPlayerName(
            string sessionToken,
            string displayName,
            [CallerMemberName] string operationName = "")
        {
            string playerName = ResolvePlayerName(sessionToken, displayName, operationName);

            if (!string.IsNullOrEmpty(sessionToken))
            {
                foreach (LogicRooms.RoomMember staleSeat in _membership.FindWaitingSeats(playerName))
                {
                    ProcessLeave(staleSeat);
                }
            }

            return playerName;
        }

        private void ProcessLeave(LogicRooms.RoomMember member)
        {
            string playerDescription = DescribeMember(member);
            LogicRooms.RoomResult result = _membership.Leave(member);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                LogInfo(Describe(LogMessages.LeftLogFormat, playerDescription, result.Room.Id));
            }
        }

        private void Subscribe(LogicRooms.RoomMember member)
        {
            Contracts.IRoomCallback callback = OperationContext.Current.GetCallbackChannel<Contracts.IRoomCallback>();
            ICommunicationObject channel = OperationContext.Current.Channel;

            _membership.Subscribe(member, callback);
            channel.Closed += (sender, e) => HandleChannelEnded(member, callback);
            channel.Faulted += (sender, e) => HandleChannelEnded(member, callback);
        }

        private void HandleChannelEnded(LogicRooms.RoomMember member, Contracts.IRoomCallback callback)
        {
            string playerDescription = DescribeMember(member);
            LogicRooms.RoomResult result = _membership.Disconnect(member, callback);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                LogInfo(Describe(LogMessages.LostConnectionLogFormat, playerDescription, result.Room.Id));
            }
        }

        private string DescribeMember(LogicRooms.RoomMember member)
        {
            return DescribePlayer(_membership.ReadDisplayName(member));
        }
    }
}
