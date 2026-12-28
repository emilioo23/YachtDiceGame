using Xunit;
using YachtDice.AuthenticationServiceReference;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages shown when a login attempt fails.
    /// </summary>
    public class LoginResultMessagesTests
    {
        private const int UnknownCode = 99;

        [Fact]
        public void GetMessage_InvalidCredentials_ReturnsTheCredentialsMessage()
        {
            string messageResult = LoginResultMessages.GetMessage(LoginResultCode.InvalidCredentials);

            Assert.Equal(Strings.Auth_ErrorInvalidOrLocked, messageResult);
        }

        [Fact]
        public void GetMessage_SuspendedByReports_ReturnsTheSuspensionMessage()
        {
            string messageResult = LoginResultMessages.GetMessage(LoginResultCode.SuspendedByReports);

            Assert.Equal(Strings.Auth_ErrorSuspendedByReports, messageResult);
        }

        [Fact]
        public void GetMessage_VerificationLocked_ReturnsTheAttemptsMessage()
        {
            string messageResult = LoginResultMessages.GetMessage(LoginResultCode.VerificationLocked);

            Assert.Equal(Strings.Dialogs_TooManyAttempts, messageResult);
        }

        [Fact]
        public void GetMessage_UnknownCode_ReturnsTheUnexpectedError()
        {
            var unknownCode = (LoginResultCode)UnknownCode;

            string messageResult = LoginResultMessages.GetMessage(unknownCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetMessage_MissingRequiredField_ReturnsTheMessageOfThatResult()
        {
            string messageResult = LoginResultMessages.GetMessage(LoginResultCode.MissingRequiredField);

            Assert.Equal(Strings.Auth_ErrorRequiredFields, messageResult);
        }

        [Fact]
        public void GetMessage_InvalidEmail_ReturnsTheMessageOfThatResult()
        {
            string messageResult = LoginResultMessages.GetMessage(LoginResultCode.InvalidEmail);

            Assert.Equal(Strings.Auth_ErrorInvalidEmail, messageResult);
        }

        [Fact]
        public void GetMessage_CodeSendFailed_ReturnsTheMessageOfThatResult()
        {
            string messageResult = LoginResultMessages.GetMessage(LoginResultCode.CodeSendFailed);

            Assert.Equal(Strings.TwoFactor_ErrorSendFailed, messageResult);
        }
    }
}
