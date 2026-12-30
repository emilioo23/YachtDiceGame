using YachtDice.Gateway;
using YachtDice.Navigation;
using YachtDice.Resources;

namespace YachtDice.Messages
{
    /// <summary>
    /// Chooses the message shown to the player when a request to the server fails or the connection is lost.
    /// </summary>
    public static class GatewayErrorMessages
    {
        /// <summary>
        /// Gets the localized message that matches the kind of failure.
        /// </summary>
        /// <param name="errorCode">Kind of failure reported by the gateway.</param>
        /// <returns>The text to show to the player.</returns>
        public static string GetMessage(GatewayErrorCode errorCode)
        {
            string message;

            switch (errorCode)
            {
                case GatewayErrorCode.ServerUnavailable:
                    message = Strings.Dialogs_ServerUnavailable;
                    break;
                case GatewayErrorCode.ServerTimedOut:
                    message = Strings.Dialogs_ServerTimedOut;
                    break;
                case GatewayErrorCode.ConnectionLost:
                    message = Strings.Dialogs_NetworkDown;
                    break;
                case GatewayErrorCode.DatabaseUnavailable:
                    message = Strings.Dialogs_DatabaseUnavailable;
                    break;
                case GatewayErrorCode.ValidationFailed:
                    message = Strings.Dialogs_InvalidData;
                    break;
                case GatewayErrorCode.SessionExpired:
                    message = Strings.Dialogs_SessionExpired;
                    break;
                case GatewayErrorCode.SessionReplaced:
                    message = Strings.Dialogs_SessionReplaced;
                    break;
                default:
                    message = Strings.Dialogs_UnexpectedError;
                    break;
            }

            return message;
        }

        /// <summary>
        /// Gets the localized message that tells the player that the connection was lost and how to continue.
        /// </summary>
        /// <param name="situation">Situation of the player when the connection was lost.</param>
        /// <returns>The text to show to the player.</returns>
        public static string GetConnectionLossMessage(ConnectionLossSituation situation)
        {
            string message;

            switch (situation)
            {
                case ConnectionLossSituation.Guest:
                    message = Strings.Dialogs_ConnectionLostGuest;
                    break;
                case ConnectionLossSituation.ResultSaved:
                    message = Strings.Dialogs_ConnectionLostResultSaved;
                    break;
                case ConnectionLossSituation.ResultNotSaved:
                    message = Strings.Dialogs_ConnectionLostResultNotSaved;
                    break;
                default:
                    message = Strings.Dialogs_ConnectionLost;
                    break;
            }

            return message;
        }
    }
}