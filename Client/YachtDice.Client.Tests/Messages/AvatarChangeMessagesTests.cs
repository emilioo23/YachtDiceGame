using Xunit;
using YachtDice.Messages;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages shown when an avatar cannot be changed.
    /// </summary>
    public class AvatarChangeMessagesTests
    {
        private const int RequiredLevel = 5;
        private const int SecondLevel = 2;
        private const int NoLevel = 0;
        private const int UnknownResultCode = 99;

        [Fact]
        public void GetMessage_AvatarLocked_IncludesTheRequiredLevel()
        {
            string messageResult = AvatarChangeMessages.GetMessage(AvatarChangeResultCode.AvatarLocked, RequiredLevel);

            Assert.Equal(string.Format(Strings.Profile_AvatarLocked, RequiredLevel), messageResult);
        }

        [Fact]
        public void GetMessage_AvatarNotFound_ReturnsTheSaveError()
        {
            string messageResult =
                AvatarChangeMessages.GetMessage(AvatarChangeResultCode.AvatarNotFound, RequiredLevel);

            Assert.Equal(Strings.Profile_AvatarSaveError, messageResult);
        }

        [Fact]
        public void GetMessage_PlayerNotFound_ReturnsTheSaveError()
        {
            string messageResult =
                AvatarChangeMessages.GetMessage(AvatarChangeResultCode.PlayerNotFound, RequiredLevel);

            Assert.Equal(Strings.Profile_AvatarSaveError, messageResult);
        }

        [Fact]
        public void GetMessage_ResultCodeOutsideTheList_ReturnsTheSaveError()
        {
            string messageResult =
                AvatarChangeMessages.GetMessage((AvatarChangeResultCode)UnknownResultCode, RequiredLevel);

            Assert.Equal(Strings.Profile_AvatarSaveError, messageResult);
        }

        [Fact]
        public void GetMessage_AvatarLockedForTheSecondLevel_IncludesThatLevel()
        {
            string messageResult = AvatarChangeMessages.GetMessage(AvatarChangeResultCode.AvatarLocked, SecondLevel);

            Assert.Equal(string.Format(Strings.Profile_AvatarLocked, SecondLevel), messageResult);
        }

        [Fact]
        public void GetMessage_AvatarLockedWithoutLevel_IncludesTheZero()
        {
            string messageResult = AvatarChangeMessages.GetMessage(AvatarChangeResultCode.AvatarLocked, NoLevel);

            Assert.Equal(string.Format(Strings.Profile_AvatarLocked, NoLevel), messageResult);
        }

        [Fact]
        public void GetMessage_AvatarNotFoundWithALevel_IgnoresTheLevel()
        {
            string messageResult = AvatarChangeMessages.GetMessage(AvatarChangeResultCode.AvatarNotFound, SecondLevel);

            Assert.Equal(Strings.Profile_AvatarSaveError, messageResult);
        }
    }
}
