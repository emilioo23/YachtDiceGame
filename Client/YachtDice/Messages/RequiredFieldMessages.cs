using YachtDice.Client.Logic.Authentication;
using YachtDice.Resources;

namespace YachtDice.Messages
{
    /// <summary>
    /// Chooses the message that tells the player which field is missing to log in or to create an account.
    /// </summary>
    public static class RequiredFieldMessages
    {
        /// <summary>
        /// Gets the localized message that asks for a field.
        /// </summary>
        /// <param name="field">Field that the player left empty.</param>
        /// <returns>The text to show to the player.</returns>
        public static string GetMessage(AccountField field)
        {
            string message;

            switch (field)
            {
                case AccountField.Identifier:
                    message = Strings.Auth_ErrorEmptyIdentifier;
                    break;
                case AccountField.FirstName:
                    message = Strings.Auth_ErrorEmptyFirstName;
                    break;
                case AccountField.LastName:
                    message = Strings.Auth_ErrorEmptyLastName;
                    break;
                case AccountField.Username:
                    message = Strings.Profile_UsernameRequired;
                    break;
                case AccountField.Email:
                    message = Strings.Auth_ErrorEmptyEmail;
                    break;
                case AccountField.Password:
                    message = Strings.Auth_ErrorEmptyPassword;
                    break;
                default:
                    message = Strings.Auth_ErrorRequiredFields;
                    break;
            }

            return message;
        }
    }
}
