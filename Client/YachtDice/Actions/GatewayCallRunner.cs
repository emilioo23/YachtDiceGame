using System;
using System.Threading.Tasks;
using System.Windows;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Resources;
using YachtDice.Utils;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Runs a call to the server from a window and shows the player a message when it fails, so each window
    /// does not repeat the same error handling.
    /// </summary>
    public static class GatewayCallRunner
    {
        /// <summary>
        /// Runs the call. A failure of the server is shown with its own message; any other failure is logged
        /// and shown as an unexpected error.
        /// </summary>
        /// <param name="owner">Window that shows the message when the call fails.</param>
        /// <param name="logger">Logger used for the unexpected failures.</param>
        /// <param name="gatewayCall">Call to run.</param>
        /// <returns>A task that finishes when the call and its error handling finish.</returns>
        public static async Task RunAsync(Window owner, AppLogger logger, Func<Task> gatewayCall)
        {
            try
            {
                await gatewayCall();
            }
            catch (GatewayException ex)
            {
                CustomDialogWindow.ShowMessage(owner, GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
            catch (Exception ex)
            {
                logger.Error(ex, LogMessages.UnexpectedErrorLogMessage);
                CustomDialogWindow.ShowMessage(owner, Strings.Dialogs_UnexpectedError);
            }
        }

        /// <summary>
        /// Runs the call and gets the text of its error, for the windows that show it in their own place.
        /// </summary>
        /// <typeparam name="TResult">Type of the answer of the server.</typeparam>
        /// <param name="gatewayCall">Call to run.</param>
        /// <param name="getErrorMessage">Gets the text of the error from the answer of the server.</param>
        /// <returns>Text of the error, or an empty text if the server accepted the call.</returns>
        public static async Task<string> GetErrorAsync<TResult>(
            Func<Task<TResult>> gatewayCall,
            Func<TResult, string> getErrorMessage)
        {
            string errorMessage;

            try
            {
                TResult result = await gatewayCall();

                errorMessage = getErrorMessage(result);
            }
            catch (GatewayException ex)
            {
                errorMessage = GatewayErrorMessages.GetMessage(ex.ErrorCode);
            }

            return errorMessage;
        }
    }
}
