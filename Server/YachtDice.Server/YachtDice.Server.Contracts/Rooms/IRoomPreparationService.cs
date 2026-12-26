using System.ServiceModel;

namespace YachtDice.Server.Contracts.Rooms
{
    /// <summary>
    /// Operations that set a room up before its game starts and start the game.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IRoomPreparationService
    {
        /// <summary>
        /// Changes the options of the room. Only the host can do it, and only before the game starts.
        /// </summary>
        /// <param name="host">Room and identifier of the player who asks for the change.</param>
        /// <param name="settings">New options of the room.</param>
        /// <returns>Outcome of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        RoomResultCode UpdateRoomSettings(RoomMember host, RoomSettings settings);

        /// <summary>
        /// Saves whether the player is ready to start and tells every player of the room.
        /// </summary>
        /// <param name="player">Room and identifier of the player.</param>
        /// <param name="isReady">True if the player is ready.</param>
        /// <returns>Outcome of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        RoomResultCode SetReady(RoomMember player, bool isReady);

        /// <summary>
        /// Adds a computer player to the room and tells everyone. Only the host can do it, before the game.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Outcome of the change.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        RoomResultCode AddComputer(RoomMember host, ComputerDifficulty difficulty);

        /// <summary>
        /// Starts the game of the room and tells every player. Only the host can do it.
        /// </summary>
        /// <param name="host">Room and identifier of the player who starts the game.</param>
        /// <returns>Outcome of the start.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        RoomResultCode StartGame(RoomMember host);
    }
}
