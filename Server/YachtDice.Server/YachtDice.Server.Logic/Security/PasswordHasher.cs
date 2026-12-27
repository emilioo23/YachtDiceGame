using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Security
{
    /// <summary>
    /// Hash of the passwords and of the recovery codes: how they are computed and how they are checked.
    /// </summary>
    public static class PasswordHasher
    {
        private const string Algorithm = "pbkdf2-sha256";
        private const char Separator = '$';
        private const int Iterations = 100000;
        private const int SaltBytes = 16;
        private const int KeyBytes = 32;
        private const int PartsCount = 4;
        private const int IterationsPart = 1;
        private const int SaltPart = 2;
        private const int KeyPart = 3;
        private const int NoIterations = 0;
        private const string HexByteFormat = "x2";
        private const string SaltedCodeFormat = "{0}:{1}";
        private const string SaltedHashFormat = "{0}{1}{2}{1}{3}{1}{4}";

        /// <summary>
        /// Computes the salted hash of a plain-text password.
        /// </summary>
        /// <param name="plainPassword">Password in plain text.</param>
        /// <returns>The algorithm, the iterations, the salt and the key, separated by dollar signs.</returns>
        /// <exception cref="ArgumentException">The password is empty or only spaces.</exception>
        public static string ComputeHash(string plainPassword)
        {
            if (string.IsNullOrWhiteSpace(plainPassword))
            {
                throw new ArgumentException(LogMessages.BlankValueMessage, nameof(plainPassword));
            }

            byte[] salt = new byte[SaltBytes];

            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(salt);
            }

            byte[] derivedKey = DeriveKey(plainPassword, salt, Iterations);

            return string.Format(
                CultureInfo.InvariantCulture,
                SaltedHashFormat,
                Algorithm,
                Separator,
                Iterations,
                Convert.ToBase64String(salt),
                Convert.ToBase64String(derivedKey));
        }

        /// <summary>
        /// Checks a plain-text password against a hash that was saved, comparing in constant time so the
        /// answer does not depend on how many characters match.
        /// </summary>
        /// <param name="plainPassword">Password written by the player.</param>
        /// <param name="storedHash">Hash saved in the database, in the salted format.</param>
        /// <returns>True if the password is the one that produced the hash.</returns>
        /// <exception cref="ArgumentException">The password or the saved hash is empty.</exception>
        public static bool Verify(string plainPassword, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(plainPassword))
            {
                throw new ArgumentException(LogMessages.BlankValueMessage, nameof(plainPassword));
            }

            if (string.IsNullOrWhiteSpace(storedHash))
            {
                throw new ArgumentException(LogMessages.BlankValueMessage, nameof(storedHash));
            }

            return IsSalted(storedHash) && VerifySalted(plainPassword, storedHash);
        }

        /// <summary>
        /// Computes the hash that is saved instead of a recovery code. It always gives the same result for the
        /// same player and code, because the server compares it with the one saved when the code was sent.
        /// </summary>
        /// <param name="playerId">Identifier of the player, mixed in so equal codes give different hashes.</param>
        /// <param name="resetCode">Code that was sent by email.</param>
        /// <returns>The hash as a lowercase hexadecimal string.</returns>
        public static string ComputeResetCodeHash(int playerId, string resetCode)
        {
            string saltedCode = string.Format(CultureInfo.InvariantCulture, SaltedCodeFormat, playerId, resetCode);

            return ComputeSha256(saltedCode);
        }

        private static bool IsSalted(string storedHash)
        {
            return storedHash.StartsWith(Algorithm + Separator, StringComparison.Ordinal);
        }

        private static bool VerifySalted(string plainPassword, string storedHash)
        {
            string[] hashParts = storedHash.Split(Separator);
            var isValid = false;

            if (hashParts.Length == PartsCount && TryReadIterations(hashParts[IterationsPart], out int iterations))
            {
                isValid = MatchesSaltedKey(plainPassword, hashParts, iterations);
            }

            return isValid;
        }

        private static bool TryReadIterations(string iterationsText, out int iterations)
        {
            bool isNumber = int.TryParse(
                iterationsText,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out iterations);

            return isNumber && iterations > NoIterations;
        }

        private static bool MatchesSaltedKey(string plainPassword, string[] hashParts, int iterations)
        {
            bool isValid;

            try
            {
                byte[] salt = Convert.FromBase64String(hashParts[SaltPart]);
                byte[] expectedKey = Convert.FromBase64String(hashParts[KeyPart]);

                isValid = AreEqual(DeriveKey(plainPassword, salt, iterations), expectedKey);
            }
            catch (FormatException)
            {
                isValid = false;
            }

            return isValid;
        }

        private static byte[] DeriveKey(string plainPassword, byte[] salt, int iterations)
        {
            byte[] derivedKey;

            using (var derivation = new Rfc2898DeriveBytes(plainPassword, salt, iterations, HashAlgorithmName.SHA256))
            {
                derivedKey = derivation.GetBytes(KeyBytes);
            }

            return derivedKey;
        }

        private static bool AreEqual(byte[] firstKey, byte[] secondKey)
        {
            int difference = firstKey.Length ^ secondKey.Length;

            for (int byteIndex = 0; byteIndex < firstKey.Length && byteIndex < secondKey.Length; byteIndex++)
            {
                difference |= firstKey[byteIndex] ^ secondKey[byteIndex];
            }

            return difference == 0;
        }

        private static string ComputeSha256(string text)
        {
            byte[] hashBytes;

            using (SHA256 sha256 = SHA256.Create())
            {
                hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(text));
            }

            var builder = new StringBuilder();

            foreach (byte currentByte in hashBytes)
            {
                builder.Append(currentByte.ToString(HexByteFormat, CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }
    }
}
