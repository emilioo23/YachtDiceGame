namespace YachtDice.Server.Logic.Email
{
    /// <summary>
    /// Contract for the email sending service.
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Tries to send an email synchronously. A delivery failure is written in the log and does not stop the
        /// operation of the caller.
        /// </summary>
        /// <param name="message">Email to send, with its recipient, subject and body.</param>
        /// <returns>True if the email was delivered to the mail server.</returns>
        bool TrySend(EmailMessage message);
    }
}