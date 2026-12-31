using System;
using YachtDice.Client.Logic.Logging;

namespace YachtDice.Client.Logic.Passkeys
{
    /// <summary>
    /// Writes and reads the base64url text that the server uses for the binary values of the passkeys.
    /// </summary>
    public static class Base64Url
    {
        private const char StandardPlus = '+';
        private const char StandardSlash = '/';
        private const char UrlMinus = '-';
        private const char UrlUnderscore = '_';
        private const char Padding = '=';
        private const int GroupSize = 4;

        /// <summary>
        /// Writes the bytes as base64url without padding.
        /// </summary>
        /// <param name="bytesToEncode">Bytes to write.</param>
        /// <returns>The base64url text.</returns>
        public static string Encode(byte[] bytesToEncode)
        {
            if (bytesToEncode == null)
            {
                throw new ArgumentNullException(nameof(bytesToEncode), LogMessages.NullDataMessage);
            }

            return Convert.ToBase64String(bytesToEncode)
                .TrimEnd(Padding)
                .Replace(StandardPlus, UrlMinus)
                .Replace(StandardSlash, UrlUnderscore);
        }

        /// <summary>
        /// Reads a base64url text, with or without padding.
        /// </summary>
        /// <param name="encodedText">Text to read.</param>
        /// <param name="decodedBytes">The bytes, or null if the text is not valid.</param>
        /// <returns>True if the text is valid base64url.</returns>
        public static bool TryDecode(string encodedText, out byte[] decodedBytes)
        {
            var isValid = false;

            decodedBytes = null;

            if (!string.IsNullOrEmpty(encodedText))
            {
                string standard = encodedText.Replace(UrlMinus, StandardPlus).Replace(UrlUnderscore, StandardSlash);
                int missingPadding = (GroupSize - (standard.Length % GroupSize)) % GroupSize;

                try
                {
                    string paddedText = standard.PadRight(standard.Length + missingPadding, Padding);

                    decodedBytes = Convert.FromBase64String(paddedText);
                    isValid = true;
                }
                catch (FormatException)
                {
                    decodedBytes = null;
                }
            }

            return isValid;
        }
    }
}
