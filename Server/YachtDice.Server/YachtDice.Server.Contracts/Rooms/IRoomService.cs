using System.ServiceModel;

namespace YachtDice.Server.Contracts.Rooms
{
    /// <summary>
    /// Operations that the clients use to create a room, enter it, set it up and start the game.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts, CallbackContract = typeof(IRoomCallback))]
    public interface IRoomService
    {
        /// <summary>
        /// Creates a room with a new code and puts the player inside as its host.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name that the player who creates the room wants to show.</param>
        /// <returns>The identifier of the player and the state of the new room.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        CreateRoomResult CreateRoom(string sessionToken, string displayName);

        /// <summary>
        /// Puts the player inside the room that has the code, if it exists and has space. If another player of
        /// the room already shows the name, the server adds a number to it. If the game of the room already
        /// started, only a player who left it can enter again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name that the player who enters wants to show.</param>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>Whether the player entered, the identifier of the player and the state of the room.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        JoinRoomResult JoinRoom(string sessionToken, string displayName, string roomCode);

        /// <summary>
        /// Puts the player inside a room of the list. A private room also needs its code.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player, or an empty text for a guest.</param>
        /// <param name="displayName">Name that the player who enters wants to show.</param>
        /// <param name="roomAccess">Room of the list that the player wants to enter and its code.</param>
        /// <returns>Whether the player entered, the identifier of the player and the state of the room.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        JoinRoomResult JoinListedRoom(string sessionToken, string displayName, RoomAccess roomAccess);

        /// <summary>
        /// Takes the player out of the room. If the player was the host, the next player becomes the host. If
        /// the game already started, the player can come back later. If the room stays empty it disappears.
        /// </summary>
        /// <param name="member">Room and identifier of the player who leaves.</param>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        void LeaveRoom(RoomMember member);
    }
}
