using YachtDice.Server.Logic.Security;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Creates the codes that let a player enter a room. They come from a secure generator, so nobody can guess
    /// one.
    /// </summary>
    internal static class RoomCodeGenerator
    {
        private const int CodeLength = 6;
        private const int FirstAlphabetIndex = 0;
        private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        /// <summary>
        /// Creates a code of letters and numbers that are not easy to confuse.
        /// </summary>
        /// <returns>The code.</returns>
        public static string Create()
        {
            var characters = new char[CodeLength];

            for (int characterIndex = 0; characterIndex < CodeLength; characterIndex++)
            {
                int alphabetIndex = SecureCodes.Next(FirstAlphabetIndex, CodeAlphabet.Length);

                characters[characterIndex] = CodeAlphabet[alphabetIndex];
            }

            return new string(characters);
        }
    }
}
