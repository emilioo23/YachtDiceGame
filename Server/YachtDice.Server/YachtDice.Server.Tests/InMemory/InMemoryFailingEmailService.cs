using YachtDice.Server.Logic.Email;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Email service that always fails, to test what happens when the email cannot be delivered.
    /// </summary>
    internal sealed class InMemoryFailingEmailService : IEmailService
    {
        /// <summary>
        /// Fails without sending the email.
        /// </summary>
        /// <param name="message">Email that is not sent.</param>
        /// <returns>Always false, as if the mail server was down.</returns>
        public bool TrySend(EmailMessage message)
        {
            return false;
        }
    }
}
