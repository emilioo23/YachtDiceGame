using Xunit;
using YachtDice.Messages;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages that tell the player how the change of password ended.
    /// </summary>
    public class PasswordChangeMessagesTests
    {
        private const int UnknownResultCode = 99;

        [Fact]
        public void GetMessage_Success_ReturnsTheChangedMessage()
        {
            string messageResult = PasswordChangeMessages.GetMessage(PasswordChangeResultCode.Success);

            Assert.Equal(Strings.Settings_Password_Changed, messageResult);
        }

        [Fact]
        public void GetMessage_WrongCurrentPassword_ReturnsTheWrongPasswordMessage()
        {
            string messageResult = PasswordChangeMessages.GetMessage(PasswordChangeResultCode.WrongCurrentPassword);

            Assert.Equal(Strings.Settings_Password_WrongCurrent, messageResult);
        }

        [Fact]
        public void GetMessage_InvalidNewPassword_ReturnsTheWeakPasswordMessage()
        {
            string messageResult = PasswordChangeMessages.GetMessage(PasswordChangeResultCode.InvalidNewPassword);

            Assert.Equal(Strings.Auth_ErrorWeakPassword, messageResult);
        }

        [Fact]
        public void GetMessage_PasswordUsedBefore_ReturnsThePasswordUsedBeforeMessage()
        {
            string messageResult = PasswordChangeMessages.GetMessage(PasswordChangeResultCode.PasswordUsedBefore);

            Assert.Equal(Strings.ResetPassword_ErrorPasswordUsedBefore, messageResult);
        }

        [Fact]
        public void GetMessage_TooManyAttempts_ReturnsTheLockedMessage()
        {
            string messageResult = PasswordChangeMessages.GetMessage(PasswordChangeResultCode.TooManyAttempts);

            Assert.Equal(Strings.Auth_ErrorTemporarilyLocked, messageResult);
        }

        [Fact]
        public void GetMessage_PlayerNotFound_ReturnsTheUnexpectedErrorMessage()
        {
            string messageResult = PasswordChangeMessages.GetMessage(PasswordChangeResultCode.PlayerNotFound);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetMessage_UnknownResult_ReturnsTheUnexpectedErrorMessage()
        {
            string messageResult = PasswordChangeMessages.GetMessage((PasswordChangeResultCode)UnknownResultCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }
    }
}
