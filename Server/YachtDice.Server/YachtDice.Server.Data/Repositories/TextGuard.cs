using System;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Guard clause that stops an operation that received an empty text before it reaches the saved data.
    /// </summary>
    public static class TextGuard
    {
        /// <summary>
        /// Throws when the text is null, empty or only spaces.
        /// </summary>
        /// <param name="requiredText">Text that was received.</param>
        /// <param name="parameterName">Name of the parameter that carries the text.</param>
        /// <exception cref="ArgumentException">The text is empty.</exception>
        public static void RejectBlank(string requiredText, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(requiredText))
            {
                throw new ArgumentException(LogMessages.BlankValueMessage, parameterName);
            }
        }
    }
}
