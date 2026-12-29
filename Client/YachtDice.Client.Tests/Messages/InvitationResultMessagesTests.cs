using Xunit;
using YachtDice.FriendServiceReference;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages shown after inviting a friend to a room.
    /// </summary>
    public class InvitationResultMessagesTests
    {
        private const int UnknownCode = 99;
        private const string FriendName = "Emilio23";
        private const string OtherFriendName = "gabrielhernandez";

        [Fact]
        public void GetMessage_Sent_IncludesTheNameOfTheFriend()
        {
            string messageResult = InvitationResultMessages.GetMessage(InvitationResultCode.Sent, FriendName);

            Assert.Equal(string.Format(Strings.Invitations_Result_Sent, FriendName), messageResult);
        }

        [Fact]
        public void GetMessage_NotFriends_ReturnsTheNotFriendsMessage()
        {
            string messageResult = InvitationResultMessages.GetMessage(InvitationResultCode.NotFriends, FriendName);

            Assert.Equal(Strings.Invitations_Result_NotFriends, messageResult);
        }

        [Fact]
        public void GetMessage_UnknownCode_ReturnsTheUnexpectedError()
        {
            var unknownCode = (InvitationResultCode)UnknownCode;

            string messageResult = InvitationResultMessages.GetMessage(unknownCode, FriendName);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetMessage_NotInRoom_ReturnsTheNotInRoomMessage()
        {
            string messageResult = InvitationResultMessages.GetMessage(InvitationResultCode.NotInRoom, FriendName);

            Assert.Equal(Strings.Invitations_Result_NotInRoom, messageResult);
        }

        [Fact]
        public void GetMessage_FriendOffline_IncludesTheNameOfTheFriend()
        {
            string messageResult = InvitationResultMessages.GetMessage(InvitationResultCode.FriendOffline, FriendName);

            Assert.Equal(string.Format(Strings.Invitations_Result_FriendOffline, FriendName), messageResult);
        }

        [Fact]
        public void GetMessage_SentWithoutName_UsesAnEmptyName()
        {
            string messageResult = InvitationResultMessages.GetMessage(InvitationResultCode.Sent, string.Empty);

            Assert.Equal(string.Format(Strings.Invitations_Result_Sent, string.Empty), messageResult);
        }

        [Fact]
        public void GetMessage_NotFriendsWithAName_IgnoresTheName()
        {
            string messageResult =
                InvitationResultMessages.GetMessage(InvitationResultCode.NotFriends, OtherFriendName);

            Assert.Equal(Strings.Invitations_Result_NotFriends, messageResult);
        }
    }
}
