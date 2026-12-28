using System;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.GameServiceReference;
using YachtDice.Gateway;
using YachtDice.Messages;

namespace YachtDice.Actions
{
    /// <summary>
    /// Moves that a player can ask the server to make, with the text of the error if the server refuses one.
    /// </summary>
    public sealed class GameActions
    {
        private readonly GameGateway _gateway;

        /// <summary>
        /// Initializes the moves with the connection that sends them.
        /// </summary>
        /// <param name="gateway">Connection of the player to the game.</param>
        /// <exception cref="ArgumentNullException">The parameter is null.</exception>
        public GameActions(GameGateway gateway)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway), LogMessages.NullGatewayMessage);
        }

        /// <summary>
        /// Rolls the dice that are not held.
        /// </summary>
        /// <param name="heldDice">Which dice the player keeps.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the move.</returns>
        public async Task<string> RollDiceAsync(bool[] heldDice)
        {
            return await RunAsync(() => _gateway.RollDiceAsync(heldDice));
        }

        /// <summary>
        /// Scores the dice in a category.
        /// </summary>
        /// <param name="category">Category that the player chose.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the move.</returns>
        public async Task<string> SelectCategoryAsync(ScoreCategory category)
        {
            return await RunAsync(() => _gateway.SelectCategoryAsync(category));
        }

        private static async Task<string> RunAsync(Func<Task<GameResultCode>> gameAction)
        {
            string errorMessage = string.Empty;

            try
            {
                GameResultCode result = await gameAction();

                if (result != GameResultCode.Success)
                {
                    errorMessage = GameResultMessages.GetMessage(result);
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
