using System;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.RoomServiceReference;

namespace YachtDice.Actions
{
    /// <summary>
    /// What the players of a room can ask the server to do, with the text of the error if the server refuses it.
    /// </summary>
    public sealed class RoomActions
    {
        private readonly RoomPreparationGateway _preparationGateway;
        private readonly RoomModerationGateway _moderationGateway;

        /// <summary>
        /// Initializes the actions with the gateways that send them.
        /// </summary>
        /// <param name="preparationGateway">Connection to the changes before the game.</param>
        /// <param name="moderationGateway">Connection to what the host decides.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomActions(RoomPreparationGateway preparationGateway, RoomModerationGateway moderationGateway)
        {
            _preparationGateway = preparationGateway
                ?? throw new ArgumentNullException(nameof(preparationGateway), LogMessages.NullDependencyMessage);
            _moderationGateway = moderationGateway
                ?? throw new ArgumentNullException(nameof(moderationGateway), LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Changes the options of the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="settings">New options of the room.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the action.</returns>
        public async Task<string> UpdateSettingsAsync(RoomMember host, RoomSettings settings)
        {
            return await RunAsync(() => _preparationGateway.UpdateSettingsAsync(host, settings));
        }

        /// <summary>
        /// Starts the game of the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the action.</returns>
        public async Task<string> StartGameAsync(RoomMember host)
        {
            return await RunAsync(() => _preparationGateway.StartGameAsync(host));
        }

        /// <summary>
        /// Tells whether the player is ready to start.
        /// </summary>
        /// <param name="player">Room and identifier of the player.</param>
        /// <param name="isReady">True if the player is ready.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the action.</returns>
        public async Task<string> SetReadyAsync(RoomMember player, bool isReady)
        {
            return await RunAsync(() => _preparationGateway.SetReadyAsync(player, isReady));
        }

        /// <summary>
        /// Adds a computer player to the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the action.</returns>
        public async Task<string> AddComputerAsync(RoomMember host, ComputerDifficulty difficulty)
        {
            return await RunAsync(() => _preparationGateway.AddComputerAsync(host, difficulty));
        }

        /// <summary>
        /// Takes another player, or a computer player, out of the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="targetPlayerId">Identifier of the player to take out.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the action.</returns>
        public async Task<string> KickPlayerAsync(RoomMember host, string targetPlayerId)
        {
            return await RunAsync(() => _moderationGateway.KickPlayerAsync(host, targetPlayerId));
        }

        /// <summary>
        /// Makes another player the host of the room.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="newHostId">Identifier of the player who becomes the host.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the action.</returns>
        public async Task<string> TransferHostAsync(RoomMember host, string newHostId)
        {
            return await RunAsync(() => _moderationGateway.TransferHostAsync(host, newHostId));
        }

        private static async Task<string> RunAsync(Func<Task<RoomResultCode>> roomAction)
        {
            string errorMessage = string.Empty;

            try
            {
                RoomResultCode result = await roomAction();

                if (result != RoomResultCode.Success)
                {
                    errorMessage = RoomResultMessages.GetMessage(result);
                }
            }
            catch (GatewayException ex)
            {
                errorMessage = GatewayErrorMessages.GetMessage(ex.ErrorCode);
            }

            return errorMessage;
        }
    }
}
