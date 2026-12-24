using System.ServiceModel;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Channel of a callback that tells how many messages it received and can be made to fail like a client
    /// that lost the connection.
    /// </summary>
    internal sealed class FakeCallbackChannel
    {
        private const string LostConnectionMessage = "The client is not connected anymore.";

        /// <summary>
        /// Gets or sets a value indicating whether the channel is open.
        /// </summary>
        public bool IsOpen { get; set; } = true;

        /// <summary>
        /// Gets or sets whether the channel fails when it receives a message, like a client that lost the connection.
        /// </summary>
        public bool IsBroken { get; set; }

        /// <summary>
        /// Gets the number of messages that the channel received.
        /// </summary>
        public int ReceivedCount { get; private set; }

        /// <summary>
        /// Receives a message of the server.
        /// </summary>
        /// <exception cref="CommunicationException">The channel is broken.</exception>
        public void Receive()
        {
            if (IsBroken)
            {
                throw new CommunicationException(LostConnectionMessage);
            }

            ReceivedCount++;
        }
    }
}
