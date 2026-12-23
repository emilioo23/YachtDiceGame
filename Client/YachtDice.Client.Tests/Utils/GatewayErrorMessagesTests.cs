using Xunit;
using YachtDice.Gateway;
using YachtDice.Navigation;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Client.Tests.Utils
{
    /// <summary>
    /// Messages shown when a call to the server fails, one for each kind of failure.
    /// </summary>
    public class GatewayErrorMessagesTests
    {
        private const int UnknownCode = 99;

        [Fact]
        public void GetMessage_ServerUnavailable_ReturnsTheServerMessage()
        {
            string message = GatewayErrorMessages.GetMessage(GatewayErrorCode.ServerUnavailable);

            Assert.Equal(Strings.Dialogs_ServerUnavailable, message);
        }

        [Fact]
        public void GetMessage_ConnectionLost_ReturnsTheLostConnectionMessage()
        {
            string message = GatewayErrorMessages.GetMessage(GatewayErrorCode.ConnectionLost);

            Assert.Equal(Strings.Dialogs_NetworkDown, message);
        }

        [Fact]
        public void GetMessage_ConnectionLost_IsNotTheMessageOfAnUnreachableServer()
        {
            string message = GatewayErrorMessages.GetMessage(GatewayErrorCode.ConnectionLost);

            Assert.NotEqual(Strings.Dialogs_ServerUnavailable, message);
        }

        [Fact]
        public void GetMessage_DatabaseUnavailable_ReturnsTheDatabaseMessage()
        {
            string message = GatewayErrorMessages.GetMessage(GatewayErrorCode.DatabaseUnavailable);

            Assert.Equal(Strings.Dialogs_DatabaseUnavailable, message);
        }

        [Fact]
        public void GetMessage_ValidationFailed_ReturnsTheInvalidDataMessage()
        {
            string message = GatewayErrorMessages.GetMessage(GatewayErrorCode.ValidationFailed);

            Assert.Equal(Strings.Dialogs_InvalidData, message);
        }

        [Fact]
        public void GetMessage_SessionReplaced_ReturnsTheSessionReplacedMessage()
        {
            string message = GatewayErrorMessages.GetMessage(GatewayErrorCode.SessionReplaced);

            Assert.Equal(Strings.Dialogs_SessionReplaced, message);
        }

        [Fact]
        public void GetMessage_UnexpectedError_ReturnsTheUnexpectedError()
        {
            string message = GatewayErrorMessages.GetMessage(GatewayErrorCode.UnexpectedError);

            Assert.Equal(Strings.Dialogs_UnexpectedError, message);
        }

        [Fact]
        public void GetMessage_CodeOutsideTheList_ReturnsTheUnexpectedError()
        {
            var unknownCode = (GatewayErrorCode)UnknownCode;

            string message = GatewayErrorMessages.GetMessage(unknownCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, message);
        }

        [Fact]
        public void GetConnectionLossMessage_RegisteredPlayer_ReturnsTheLogInAgainMessage()
        {
            string message = GatewayErrorMessages.GetConnectionLossMessage(ConnectionLossSituation.RegisteredPlayer);

            Assert.Equal(Strings.Dialogs_ConnectionLost, message);
        }

        [Fact]
        public void GetConnectionLossMessage_Guest_ReturnsTheGuestMessage()
        {
            string message = GatewayErrorMessages.GetConnectionLossMessage(ConnectionLossSituation.Guest);

            Assert.Equal(Strings.Dialogs_ConnectionLostGuest, message);
        }

        [Fact]
        public void GetConnectionLossMessage_ResultSaved_ReturnsTheResultSavedMessage()
        {
            string message = GatewayErrorMessages.GetConnectionLossMessage(ConnectionLossSituation.ResultSaved);

            Assert.Equal(Strings.Dialogs_ConnectionLostResultSaved, message);
        }

        [Fact]
        public void GetConnectionLossMessage_ResultNotSaved_ReturnsTheResultNotSavedMessage()
        {
            string message = GatewayErrorMessages.GetConnectionLossMessage(ConnectionLossSituation.ResultNotSaved);

            Assert.Equal(Strings.Dialogs_ConnectionLostResultNotSaved, message);
        }
    }
}
