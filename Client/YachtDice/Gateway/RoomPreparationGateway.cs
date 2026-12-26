using System.Threading.Tasks;
using YachtDice.RoomServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the changes that a room allows before its game.
    /// </summary>
    public class RoomPreparationGateway : RoomGatewayBase<RoomPreparationServiceClient, IRoomPreparationService>
    {
        /// <summary>
        /// Asks the server to change the options of the room. Only the host can do it.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="settings">New options of the room.</param>
        /// <returns>Outcome of the change.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<RoomResultCode> UpdateSettingsAsync(RoomMember host, RoomSettings settings)
        {
            RoomResultCode result = await ExecuteAsync(client => client.UpdateRoomSettings(host, settings));

            return result;
        }

        /// <summary>
        /// Asks the server to start the game. Only the host can do it. When it is done, the server tells every
        /// player of the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <returns>Outcome of the start.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<RoomResultCode> StartGameAsync(RoomMember host)
        {
            RoomResultCode result = await ExecuteAsync(client => client.StartGame(host));

            return result;
        }

        /// <summary>
        /// Tells the server whether the player is ready to start. The server tells every player of the room.
        /// </summary>
        /// <param name="player">Room and identifier of the player.</param>
        /// <param name="isReady">True if the player is ready.</param>
        /// <returns>Outcome of the change.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<RoomResultCode> SetReadyAsync(RoomMember player, bool isReady)
        {
            RoomResultCode result = await ExecuteAsync(client => client.SetReady(player, isReady));

            return result;
        }

        /// <summary>
        /// Asks the server to add a computer player to the room. Only the host can do it, before the game
        /// starts. When it is done, the server tells every player of the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Outcome of the change.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<RoomResultCode> AddComputerAsync(RoomMember host, ComputerDifficulty difficulty)
        {
            RoomResultCode result = await ExecuteAsync(client => client.AddComputer(host, difficulty));

            return result;
        }
    }
}
