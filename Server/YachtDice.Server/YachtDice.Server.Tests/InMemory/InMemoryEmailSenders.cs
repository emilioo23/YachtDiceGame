using YachtDice.Server.Logic.Email;
using YachtDice.Server.Logic.Security;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Builds the senders of emails with a code that the server builds when it starts, so each test can give
    /// the services the sender they need.
    /// </summary>
    internal static class InMemoryEmailSenders
    {
        private const string TwoFactorSubjectResourceKey = "TwoFactor_EmailSubject";
        private const string TwoFactorBodyResourceKey = "TwoFactor_EmailBody";
        private const string PasswordResetSubjectResourceKey = "PasswordReset_EmailSubject";
        private const string PasswordResetBodyResourceKey = "PasswordReset_EmailBody";

        /// <summary>
        /// Creates the sender of the verification code of the two-step verification.
        /// </summary>
        /// <param name="emailService">Service that delivers the email.</param>
        /// <returns>The sender with the template of the verification code.</returns>
        public static CodeEmailSender CreateTwoFactor(IEmailService emailService)
        {
            var template = new CodeEmailTemplate(
                TwoFactorSubjectResourceKey,
                TwoFactorBodyResourceKey,
                SecureCodes.ExpirationMinutes);

            return new CodeEmailSender(emailService, template);
        }

        /// <summary>
        /// Creates the sender of the code to recover a password.
        /// </summary>
        /// <param name="emailService">Service that delivers the email.</param>
        /// <returns>The sender with the template of the recovery code.</returns>
        public static CodeEmailSender CreatePasswordReset(IEmailService emailService)
        {
            var template = new CodeEmailTemplate(
                PasswordResetSubjectResourceKey,
                PasswordResetBodyResourceKey,
                SecureCodes.ExpirationMinutes);

            return new CodeEmailSender(emailService, template);
        }
    }
}
