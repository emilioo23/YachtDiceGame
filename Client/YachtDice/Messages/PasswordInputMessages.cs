using YachtDice.Client.Logic.Authentication;
using YachtDice.Resources;

namespace YachtDice.Messages
{
    /// <summary>
    /// Chooses the message that tells the player what is wrong with the passwords that were written.
    /// </summary>
    public static class PasswordInputMessages
    {
        /// <summary>
        /// Gets the message for a problem found before asking the server.
        /// </summary>
        /// <param name="status">Problem that was found.</param>
        /// <returns>The text to show to the player.</returns>
        public static string GetMessage(PasswordChangeStatus status)
        {
            string message;

            switch (status)
            {
                case PasswordChangeStatus.IncompleteCode:
                    message = Strings.ResetPassword_ErrorIncompleteCode;
                    break;
                case PasswordChangeStatus.EmptyCurrentPassword:
                    message = Strings.Settings_Password_ErrorEmptyCurrent;
                    break;
                case PasswordChangeStatus.EmptyNewPassword:
                    message = Strings.ResetPassword_ErrorEmptyPassword;
                    break;
                case PasswordChangeStatus.PasswordsDoNotMatch:
                    message = Strings.ResetPassword_ErrorPasswordsDoNotMatch;
                    break;
                default:
                    message = Strings.Dialogs_UnexpectedError;
                    break;
            }

            return message;
        }
    }
}
