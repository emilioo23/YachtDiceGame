using Xunit;
using YachtDice.FriendServiceReference;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages that tell the player how a report ended, and the names of the reasons.
    /// </summary>
    public class ReportResultMessagesTests
    {
        private const int UnknownResultCode = 99;

        [Fact]
        public void GetMessage_Sent_ReturnsTheThankYouMessage()
        {
            string messageResult = ReportResultMessages.GetMessage(ReportResultCode.Sent);

            Assert.Equal(Strings.Report_Result_Sent, messageResult);
        }

        [Theory]
        [InlineData(ReportResultCode.PlayerNotFound)]
        [InlineData(ReportResultCode.NoRecentGame)]
        public void GetMessage_PlayerThatCannotBeReported_ReturnsTheNotAllowedMessage(ReportResultCode resultCode)
        {
            string messageResult = ReportResultMessages.GetMessage(resultCode);

            Assert.Equal(Strings.Report_Result_NotAllowed, messageResult);
        }

        [Fact]
        public void GetMessage_AlreadyReported_ReturnsTheAlreadyReportedMessage()
        {
            string messageResult = ReportResultMessages.GetMessage(ReportResultCode.AlreadyReported);

            Assert.Equal(Strings.Report_Result_AlreadyReported, messageResult);
        }

        [Fact]
        public void GetMessage_CannotReportSelf_ReturnsTheSelfReportMessage()
        {
            string messageResult = ReportResultMessages.GetMessage(ReportResultCode.CannotReportSelf);

            Assert.Equal(Strings.Report_Result_CannotReportSelf, messageResult);
        }

        [Fact]
        public void GetMessage_InvalidComment_ReturnsTheLongCommentMessage()
        {
            string messageResult = ReportResultMessages.GetMessage(ReportResultCode.InvalidComment);

            Assert.Equal(Strings.Report_Result_InvalidComment, messageResult);
        }

        [Fact]
        public void GetMessage_UnknownResult_ReturnsTheUnexpectedErrorMessage()
        {
            string messageResult = ReportResultMessages.GetMessage((ReportResultCode)UnknownResultCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetReasonName_Cheating_ReturnsTheCheatingName()
        {
            string reasonNameResult = ReportResultMessages.GetReasonName(ReportReason.Cheating);

            Assert.Equal(Strings.Report_Reason_Cheating, reasonNameResult);
        }
    }
}
