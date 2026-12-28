using Xunit;
using YachtDice.Messages;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages that tell the player how the creation of the backup codes ended.
    /// </summary>
    public class BackupCodesMessagesTests
    {
        private const int UnknownResultCode = 99;

        [Fact]
        public void GetMessage_Created_ReturnsTheKeepThemSafeMessage()
        {
            string messageResult = BackupCodesMessages.GetMessage(BackupCodesResultCode.Created);

            Assert.Equal(Strings.Settings_Security_BackupCodesCreated, messageResult);
        }

        [Fact]
        public void GetMessage_InvalidPassword_ReturnsTheInvalidCredentialsMessage()
        {
            string messageResult = BackupCodesMessages.GetMessage(BackupCodesResultCode.InvalidPassword);

            Assert.Equal(Strings.Dialogs_InvalidCredentials, messageResult);
        }

        [Fact]
        public void GetMessage_TwoFactorDisabled_ReturnsTheTurnOnVerificationMessage()
        {
            string messageResult = BackupCodesMessages.GetMessage(BackupCodesResultCode.TwoFactorDisabled);

            Assert.Equal(Strings.Settings_Security_BackupCodesOff, messageResult);
        }

        [Fact]
        public void GetMessage_PlayerNotFound_ReturnsTheUnavailableMessage()
        {
            string messageResult = BackupCodesMessages.GetMessage(BackupCodesResultCode.PlayerNotFound);

            Assert.Equal(Strings.Settings_Security_TwoFactorUnavailableMessage, messageResult);
        }

        [Fact]
        public void GetMessage_UnknownResult_ReturnsTheUnexpectedErrorMessage()
        {
            string messageResult = BackupCodesMessages.GetMessage((BackupCodesResultCode)UnknownResultCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }
    }
}
