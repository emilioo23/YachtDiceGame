using System;
using System.Linq;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace YachtDice.Server.Logic.Security
{
    /// <summary>
    /// Rules of the credentials: validation of names, emails and passwords.
    /// </summary>
    public static class CredentialRules
    {
        /// <summary>
        /// Minimum number of characters of a username.
        /// </summary>
        public const int UsernameMinLength = 3;

        /// <summary>
        /// Maximum number of characters of a username. It is the size of the column in the database.
        /// </summary>
        public const int UsernameMaxLength = 20;

        /// <summary>
        /// Minimum number of characters of a password.
        /// </summary>
        public const int PasswordMinLength = 8;

        /// <summary>
        /// Maximum number of characters of a password.
        /// </summary>
        public const int PasswordMaxLength = 64;

        /// <summary>
        /// Maximum number of characters of an email address. It is the size of the column in the database.
        /// </summary>
        public const int EmailMaxLength = 100;

        /// <summary>
        /// Minimum number of characters of a first name or a last name.
        /// </summary>
        public const int NameMinLength = 2;

        /// <summary>
        /// Maximum number of characters of a first name or a last name. It is the size of the column in the
        /// database.
        /// </summary>
        public const int NameMaxLength = 50;

        private const string UsernameCharactersPattern = "^[A-Za-z0-9._]+$";
        private const string PersonNamePattern = @"^\p{L}+([ '\-]\p{L}+)*$";
        private const string EmailDomainPattern = @"^[\p{L}\p{N}\-]+(\.[\p{L}\p{N}\-]+)+$";
        private const int RegexTimeoutMilliseconds = 100;

        private static readonly Regex _usernameCharacters = new Regex(
            UsernameCharactersPattern,
            RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds));
        private static readonly Regex _personNameCharacters = new Regex(
            PersonNamePattern,
            RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds));
        private static readonly Regex _emailDomain = new Regex(
            EmailDomainPattern,
            RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds));

        /// <summary>
        /// Indicates whether a first name or a last name has a valid length and is made only of letters, with
        /// single spaces, hyphens or apostrophes between the words (for example "Mary Jane", "Anne-Marie" or
        /// "O'Brien"). Digits and symbols are not allowed.
        /// </summary>
        /// <param name="personName">Name already trimmed.</param>
        /// <returns>True if the name can be used.</returns>
        public static bool IsValidPersonName(string personName)
        {
            bool hasValidLength = personName != null
                && personName.Length >= NameMinLength
                && personName.Length <= NameMaxLength;

            return hasValidLength && _personNameCharacters.IsMatch(personName);
        }

        /// <summary>
        /// Indicates whether the username has a valid length and only uses letters without accents, digits,
        /// dots and underscores.
        /// </summary>
        /// <param name="username">Username already trimmed.</param>
        /// <returns>True if the username can be used.</returns>
        public static bool IsValidUsername(string username)
        {
            bool hasValidLength = username != null
                && username.Length >= UsernameMinLength
                && username.Length <= UsernameMaxLength;

            return hasValidLength && _usernameCharacters.IsMatch(username);
        }

        /// <summary>
        /// Indicates whether the password has a valid length and at least one letter and one digit.
        /// </summary>
        /// <param name="password">Password written by the player.</param>
        /// <returns>True if the password is strong enough.</returns>
        public static bool IsStrongPassword(string password)
        {
            bool hasValidLength = password != null
                && password.Length >= PasswordMinLength
                && password.Length <= PasswordMaxLength;

            bool hasLetter = hasValidLength && password.Any(char.IsLetter);
            bool hasLetterAndDigit = hasLetter && password.Any(char.IsDigit);

            return hasLetterAndDigit;
        }

        /// <summary>
        /// Tells whether the text is an email address written correctly, with a complete domain such as
        /// "gmail.com".
        /// </summary>
        /// <param name="email">Text to check, without spaces around it.</param>
        /// <returns>True if the text is a valid email address; false for empty or malformed text.</returns>
        public static bool IsValid(string email)
        {
            var isValid = false;

            if (!string.IsNullOrWhiteSpace(email) && email.Length <= CredentialRules.EmailMaxLength)
            {
                try
                {
                    var address = new MailAddress(email);
                    bool isOnlyAddress = address.Address == email;

                    isValid = isOnlyAddress && _emailDomain.IsMatch(address.Host);
                }
                catch (FormatException)
                {
                    isValid = false;
                }
            }

            return isValid;
        }
    }
}
