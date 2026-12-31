using System;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Passkeys
{
    /// <summary>
    /// Writes and reads the base64url text that the client uses for the binary values of the passkeys.
    /// </summary>
    public static class Base64Url
    {
        /// <summary>
        /// Maximum length accepted for the base64url texts that the client sends.
        /// </summary>
        public const int MaxEncodedLength = 8192;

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
        /// <exception cref="ArgumentNullException">The bytes are null.</exception>
        public static string Encode(byte[] bytesToEncode)
        {
            if (bytesToEncode == null)
            {
                throw new ArgumentNullException(nameof(bytesToEncode), LogMessages.PasskeyNullDataMessage);
            }

            string text = Convert.ToBase64String(bytesToEncode)
                .TrimEnd(Padding)
                .Replace(StandardPlus, UrlMinus)
                .Replace(StandardSlash, UrlUnderscore);

            return text;
        }

        /// <summary>
        /// Reads a base64url text, with or without padding.
        /// </summary>
        /// <param name="encodedText">Text to read.</param>
        /// <param name="decodedBytes">Bytes of the text; null if the text is not valid.</param>
        /// <returns>True if the text is valid base64url.</returns>
        public static bool TryDecode(string encodedText, out byte[] decodedBytes)
        {
            var isValid = false;

            decodedBytes = null;

            if (!string.IsNullOrEmpty(encodedText) && encodedText.Length <= MaxEncodedLength)
            {
                string standard = encodedText.Replace(UrlMinus, StandardPlus).Replace(UrlUnderscore, StandardSlash);
                int missingPadding = (GroupSize - standard.Length % GroupSize) % GroupSize;
                string paddedText = standard.PadRight(standard.Length + missingPadding, Padding);

                isValid = TryConvert(paddedText, out decodedBytes);
            }

            return isValid;
        }

        private static bool TryConvert(string paddedText, out byte[] decodedBytes)
        {
            bool isValid;

            try
            {
                decodedBytes = Convert.FromBase64String(paddedText);
                isValid = true;
            }
            catch (FormatException)
            {
                decodedBytes = null;
                isValid = false;
            }

            return isValid;
        }
    }
}
