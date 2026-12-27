using System;

namespace YachtDice.Server.Logic.Moderation
{
    /// <summary>
    /// Hides the offensive words of the chat messages.
    /// </summary>
    public interface IMessageCensor
    {
        /// <summary>
        /// Replaces each offensive word of a message with as many asterisks as letters it has.
        /// </summary>
        /// <param name="message">Message to censor.</param>
        /// <returns>The message with the offensive words hidden.</returns>
        /// <exception cref="ArgumentNullException">The message is null.</exception>
        string Censor(string message);
    }
}
