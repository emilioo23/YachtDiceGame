using YachtDice.Server.Logic.Email;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Email service that always fails, to test what happens when the email cannot be delivered.
    /// </summary>
    internal sealed class InMemoryFailingEmailService : IEmailService
    {
        /// <inheritdoc />
        public bool TrySend(EmailMessage message)
        {
            return false;
        }
    }
}
