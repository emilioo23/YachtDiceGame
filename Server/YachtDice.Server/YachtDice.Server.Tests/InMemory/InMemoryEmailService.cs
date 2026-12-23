using System.Collections.Generic;
using YachtDice.Server.Logic.Email;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Remembers the recipients of the emails instead of sending them, so the tests do not need the network.
    /// </summary>
    internal sealed class InMemoryEmailService : IEmailService
    {
        private readonly List<string> _recipients = new List<string>();

        /// <summary>
        /// Gets the addresses that received an email, in order.
        /// </summary>
        public IReadOnlyList<string> Recipients => _recipients;

        /// <summary>
        /// Gets the last email that was sent, or null if none was sent.
        /// </summary>
        public EmailMessage LastMessage { get; private set; }

        /// <inheritdoc />
        public bool TrySend(EmailMessage message)
        {
            _recipients.Add(message.ToAddress);
            LastMessage = message;

            return true;
        }
    }
}
