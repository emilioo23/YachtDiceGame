using System;
using Xunit;
using YachtDice.FriendServiceReference;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Sentences that the list of received invitations shows under the name of the friend.
    /// </summary>
    public class ReceivedInvitationTextsTests
    {
        private const string HourFormat = "t";
        private const string RoomCode = "ABC123";

        private static readonly DateTime _sampleDate = new DateTime(2026, 11, 16, 18, 30, 0, DateTimeKind.Utc);

        [Fact]
        public void Describe_OpenRoom_ShowsTheRoomAndTheHour()
        {
            var invitation = new ReceivedInvitation { RoomCode = RoomCode, SentAt = _sampleDate, IsRoomOpen = true };
            string textExpected = string.Format(Strings.Friends_Invitation_OpenFormat, RoomCode, FormatHour());

            string textResult = ReceivedInvitationTexts.Describe(invitation);

            Assert.Equal(textExpected, textResult);
        }

        [Fact]
        public void Describe_ClosedRoom_SaysTheRoomIsClosed()
        {
            var invitation = new ReceivedInvitation { RoomCode = RoomCode, SentAt = _sampleDate };
            string textExpected = string.Format(Strings.Friends_Invitation_ClosedFormat, RoomCode, FormatHour());

            string textResult = ReceivedInvitationTexts.Describe(invitation);

            Assert.Equal(textExpected, textResult);
        }

        private static string FormatHour()
        {
            return _sampleDate.ToLocalTime().ToString(HourFormat);
        }
    }
}
