using System;
using System.ServiceModel;
using System.Threading.Tasks;
using YachtDice.Callbacks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Models;
using YachtDice.RoomServiceReference;
using RoomFault = YachtDice.RoomServiceReference.ServiceFault;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Keeps the player connected to a room of the server while the lobby and the game are open, and keeps
    /// the last state of the room that the server sent. One gateway belongs to one player in one room.
    /// </summary>
    public class RoomGateway : DuplexGatewayBase<RoomServiceClient>
    {
        /// <summary>
        /// Initializes the gateway for the player.
        /// </summary>
        /// <param name="session">Session of the player who uses the room.</param>
        public RoomGateway(PlayerSession session)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
        }

        /// <summary>
        /// Event triggered when something changes in the room. It can be raised from any thread.
        /// </summary>
        public event Action<RoomState, RoomEventType> RoomChanged;

        /// <summary>
        /// Gets the session of the player who uses the room.
        /// </summary>
        public PlayerSession Session { get; }

        /// <summary>
        /// Gets the name of the player who uses the room.
        /// </summary>
        public string PlayerId { get; private set; } = string.Empty;

        /// <summary>
        /// Gets the last state of the room that the server sent. It has no code if the player is not in a room.
        /// </summary>
        public RoomState CurrentRoom { get; private set; } = CreateEmptyRoom();

        /// <summary>
        /// Creates a room and puts the player inside as its host.
        /// </summary>
        /// <returns>The state of the new room, with the code that the other players type to enter.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task CreateRoomAsync()
        {
            CreateRoomResult result = await ConnectAndExecuteAsync(
                client => client.CreateRoom(Session.SessionToken, Session.DisplayName));

            PlayerId = result.PlayerId;
            CurrentRoom = result.Room;
        }

        /// <summary>
        /// Puts the player inside the room that has the code. If the player cannot enter, the connection is
        /// closed.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>Whether the player entered or why not.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<RoomResultCode> JoinRoomAsync(string roomCode)
        {
            JoinRoomResult result = await ConnectAndExecuteAsync(
                client => client.JoinRoom(Session.SessionToken, Session.DisplayName, roomCode));

            return await ApplyJoinResultAsync(result);
        }

        /// <summary>
        /// Puts the player inside a room of the list of rooms. A private room also needs its code. If the
        /// player cannot enter, the connection is closed.
        /// </summary>
        /// <param name="roomAccess">Room of the list that the player wants to enter and its code.</param>
        /// <returns>Whether the player entered or why not.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<RoomResultCode> JoinListedRoomAsync(RoomAccess roomAccess)
        {
            JoinRoomResult result = await ConnectAndExecuteAsync(
                client => client.JoinListedRoom(Session.SessionToken, Session.DisplayName, roomAccess));

            return await ApplyJoinResultAsync(result);
        }

        /// <summary>
        /// Takes the player out of the room and closes the connection. If the connection was already lost, the
        /// server took the player out when it noticed, so there is nothing to do.
        /// </summary>
        /// <returns>A task that finishes when the player left.</returns>
        /// <exception cref="GatewayException">
        /// The server could not be told. The connection is closed anyway, so the server takes the player out
        /// when it notices.
        /// </exception>
        public async Task LeaveRoomAsync()
        {
            if (IsConnected)
            {
                RoomMember member = CreateMember();

                try
                {
                    await ExecuteAsync(client => client.LeaveRoom(member));
                }
                finally
                {
                    await CloseAsync();
                }
            }
        }

        /// <summary>
        /// Tells the server which player of which room asks for something.
        /// </summary>
        /// <returns>Room and identifier of the player.</returns>
        public RoomMember CreateMember()
        {
            var member = new RoomMember
            {
                PlayerId = PlayerId,
                RoomCode = CurrentRoom.Code
            };

            return member;
        }

        /// <inheritdoc />
        protected override RoomServiceClient CreateClient()
        {
            var callbackHandler = new RoomCallbackHandler();
            callbackHandler.RoomChanged += HandleRoomChanged;

            var client = new RoomServiceClient(new InstanceContext(callbackHandler));
            ServerAddress.Apply(client.Endpoint);

            return client;
        }

        /// <inheritdoc />
        protected override GatewayErrorCode GetErrorCode(FaultException fault)
        {
            var typedFault = fault as FaultException<RoomFault>;

            return GatewayErrorCodeParser.Parse(typedFault?.Detail.Code);
        }

        private static RoomState CreateEmptyRoom()
        {
            var room = new RoomState
            {
                Code = string.Empty,
                HostId = string.Empty,
                Players = new RoomPlayer[] { },
                AbsentPlayers = new RoomPlayer[] { },
                Settings = new RoomSettings()
            };

            return room;
        }

        private async Task<RoomResultCode> ApplyJoinResultAsync(JoinRoomResult result)
        {
            if (result.Code == RoomResultCode.Success)
            {
                PlayerId = result.PlayerId;
                CurrentRoom = result.Room;
            }
            else
            {
                await CloseAsync();
            }

            return result.Code;
        }

        private void HandleRoomChanged(RoomState room, RoomEventType eventType)
        {
            CurrentRoom = room;
            RoomChanged?.Invoke(room, eventType);
        }
    }
}
