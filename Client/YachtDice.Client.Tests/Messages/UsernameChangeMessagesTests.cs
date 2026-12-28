using Xunit;
using YachtDice.Messages;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages that explain why a username could not be changed.
    /// </summary>
    public class UsernameChangeMessagesTests
    {
        private const int UnknownResultCode = 99;

        [Fact]
        public void GetMessage_InvalidUsername_ReturnsTheRulesOfTheUsername()
        {
            string messageResult = UsernameChangeMessages.GetMessage(UsernameChangeResultCode.InvalidUsername);

            Assert.Equal(Strings.Auth_ErrorInvalidUsername, messageResult);
        }

        [Fact]
        public void GetMessage_OffensiveUsername_ReturnsTheOffensiveWordMessage()
        {
            string messageResult = UsernameChangeMessages.GetMessage(UsernameChangeResultCode.OffensiveUsername);

            Assert.Equal(Strings.Auth_ErrorOffensiveUsername, messageResult);
        }

        [Fact]
        public void GetMessage_UsernameAlreadyTaken_ReturnsTheTakenMessage()
        {
            string messageResult = UsernameChangeMessages.GetMessage(UsernameChangeResultCode.UsernameAlreadyTaken);

            Assert.Equal(Strings.Dialogs_UsernameTaken, messageResult);
        }

        [Fact]
        public void GetMessage_PlayerNotFound_ReturnsTheSaveError()
        {
            string messageResult = UsernameChangeMessages.GetMessage(UsernameChangeResultCode.PlayerNotFound);

            Assert.Equal(Strings.Profile_UsernameSaveError, messageResult);
        }

        [Fact]
        public void GetMessage_ResultCodeOutsideTheList_ReturnsTheSaveError()
        {
            string messageResult = UsernameChangeMessages.GetMessage((UsernameChangeResultCode)UnknownResultCode);

            Assert.Equal(Strings.Profile_UsernameSaveError, messageResult);
        }
    }
}
