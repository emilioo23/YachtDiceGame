using Xunit;
using YachtDice.Server.Logic.Email;

namespace YachtDice.Server.Tests.Email
{
    /// <summary>
    /// Checks that the email service reports the emails that cannot be sent.
    /// </summary>
    public class EmailServiceTests
    {
        private const string AnySubject = "Subject";
        private const string AnyBody = "Body";

        private readonly EmailService _service = new EmailService();

        [Fact]
        public void TrySend_NullMessage_ReturnsFalse()
        {
            bool isSent = _service.TrySend(null);

            Assert.False(isSent);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void TrySend_EmptyRecipient_ReturnsFalse(string toAddress)
        {
            var message = new EmailMessage { ToAddress = toAddress, Subject = AnySubject, Body = AnyBody };

            bool isSent = _service.TrySend(message);

            Assert.False(isSent);
        }
    }
}
