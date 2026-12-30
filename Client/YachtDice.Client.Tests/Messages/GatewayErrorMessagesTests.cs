using Xunit;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Navigation;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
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
            string messageResult = GatewayErrorMessages.GetMessage(GatewayErrorCode.ServerUnavailable);

            Assert.Equal(Strings.Dialogs_ServerUnavailable, messageResult);
        }

        [Fact]
        public void GetMessage_ServerTimedOut_ReturnsTheSlowServerMessage()
        {
            string messageResult = GatewayErrorMessages.GetMessage(GatewayErrorCode.ServerTimedOut);

            Assert.Equal(Strings.Dialogs_ServerTimedOut, messageResult);
        }

        [Fact]
        public void GetMessage_ConnectionLost_ReturnsTheLostConnectionMessage()
        {
            string messageResult = GatewayErrorMessages.GetMessage(GatewayErrorCode.ConnectionLost);

            Assert.Equal(Strings.Dialogs_NetworkDown, messageResult);
        }

        [Fact]
        public void GetMessage_ConnectionLost_IsNotTheMessageOfAnUnreachableServer()
        {
            string messageResult = GatewayErrorMessages.GetMessage(GatewayErrorCode.ConnectionLost);

            Assert.NotEqual(Strings.Dialogs_ServerUnavailable, messageResult);
        }

        [Fact]
        public void GetMessage_DatabaseUnavailable_ReturnsTheDatabaseMessage()
        {
            string messageResult = GatewayErrorMessages.GetMessage(GatewayErrorCode.DatabaseUnavailable);

            Assert.Equal(Strings.Dialogs_DatabaseUnavailable, messageResult);
        }

        [Fact]
        public void GetMessage_ValidationFailed_ReturnsTheInvalidDataMessage()
        {
            string messageResult = GatewayErrorMessages.GetMessage(GatewayErrorCode.ValidationFailed);

            Assert.Equal(Strings.Dialogs_InvalidData, messageResult);
        }

        [Fact]
        public void GetMessage_SessionReplaced_ReturnsTheSessionReplacedMessage()
        {
            string messageResult = GatewayErrorMessages.GetMessage(GatewayErrorCode.SessionReplaced);

            Assert.Equal(Strings.Dialogs_SessionReplaced, messageResult);
        }

        [Fact]
        public void GetMessage_UnexpectedError_ReturnsTheUnexpectedError()
        {
            string messageResult = GatewayErrorMessages.GetMessage(GatewayErrorCode.UnexpectedError);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetMessage_CodeOutsideTheList_ReturnsTheUnexpectedError()
        {
            var unknownCode = (GatewayErrorCode)UnknownCode;

            string messageResult = GatewayErrorMessages.GetMessage(unknownCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetConnectionLossMessage_RegisteredPlayer_ReturnsTheLogInAgainMessage()
        {
            string messageResult =
                GatewayErrorMessages.GetConnectionLossMessage(ConnectionLossSituation.RegisteredPlayer);

            Assert.Equal(Strings.Dialogs_ConnectionLost, messageResult);
        }

        [Fact]
        public void GetConnectionLossMessage_Guest_ReturnsTheGuestMessage()
        {
            string messageResult = GatewayErrorMessages.GetConnectionLossMessage(ConnectionLossSituation.Guest);

            Assert.Equal(Strings.Dialogs_ConnectionLostGuest, messageResult);
        }

        [Fact]
        public void GetConnectionLossMessage_ResultSaved_ReturnsTheResultSavedMessage()
        {
            string messageResult = GatewayErrorMessages.GetConnectionLossMessage(ConnectionLossSituation.ResultSaved);

            Assert.Equal(Strings.Dialogs_ConnectionLostResultSaved, messageResult);
        }

        [Fact]
        public void GetConnectionLossMessage_ResultNotSaved_ReturnsTheResultNotSavedMessage()
        {
            string messageResult =
                GatewayErrorMessages.GetConnectionLossMessage(ConnectionLossSituation.ResultNotSaved);

            Assert.Equal(Strings.Dialogs_ConnectionLostResultNotSaved, messageResult);
        }
    }
}
