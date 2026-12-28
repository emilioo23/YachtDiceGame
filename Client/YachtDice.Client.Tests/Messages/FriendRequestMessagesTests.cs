using Xunit;
using YachtDice.FriendServiceReference;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages shown after a friend request is sent.
    /// </summary>
    public class FriendRequestMessagesTests
    {
        private const int UnknownCode = 99;

        [Fact]
        public void GetMessage_SelfRequest_ReturnsTheSelfRequestMessage()
        {
            string messageResult = FriendRequestMessages.GetMessage(FriendRequestResultCode.SelfRequest);

            Assert.Equal(Strings.Friends_Result_SelfRequest, messageResult);
        }

        [Fact]
        public void GetMessage_AlreadyFriends_ReturnsTheFriendsMessage()
        {
            string messageResult = FriendRequestMessages.GetMessage(FriendRequestResultCode.AlreadyFriends);

            Assert.Equal(Strings.Friends_Result_AlreadyFriends, messageResult);
        }

        [Fact]
        public void GetMessage_UnknownCode_ReturnsTheUnexpectedError()
        {
            var unknownCode = (FriendRequestResultCode)UnknownCode;

            string messageResult = FriendRequestMessages.GetMessage(unknownCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetMessage_RequestSent_ReturnsTheMessageOfThatResult()
        {
            string messageResult = FriendRequestMessages.GetMessage(FriendRequestResultCode.RequestSent);

            Assert.Equal(Strings.Friends_Result_RequestSent, messageResult);
        }

        [Fact]
        public void GetMessage_RequestAlreadyReceived_ReturnsTheMessageOfThatResult()
        {
            string messageResult = FriendRequestMessages.GetMessage(FriendRequestResultCode.RequestAlreadyReceived);

            Assert.Equal(Strings.Friends_Result_RequestAlreadyReceived, messageResult);
        }

        [Fact]
        public void GetMessage_InvalidUsername_ReturnsTheMessageOfThatResult()
        {
            string messageResult = FriendRequestMessages.GetMessage(FriendRequestResultCode.InvalidUsername);

            Assert.Equal(Strings.Friends_Result_InvalidUsername, messageResult);
        }

        [Fact]
        public void GetMessage_UsernameNotFound_ReturnsTheMessageOfThatResult()
        {
            string messageResult = FriendRequestMessages.GetMessage(FriendRequestResultCode.UsernameNotFound);

            Assert.Equal(Strings.Friends_Result_UsernameNotFound, messageResult);
        }

        [Fact]
        public void GetMessage_AlreadyRequested_ReturnsTheMessageOfThatResult()
        {
            string messageResult = FriendRequestMessages.GetMessage(FriendRequestResultCode.AlreadyRequested);

            Assert.Equal(Strings.Friends_Result_AlreadyRequested, messageResult);
        }
    }
}
