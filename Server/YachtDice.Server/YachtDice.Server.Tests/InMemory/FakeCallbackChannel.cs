using System;
using System.ServiceModel;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Channel of a callback that tells how many messages it received and can be made to fail like a client
    /// that lost the connection.
    /// </summary>
    internal sealed class FakeCallbackChannel : ICommunicationObject
    {
        private const string LostConnectionMessage = "The client is not connected anymore.";

        /// <inheritdoc />
        public event EventHandler Closed
        {
            add
            {
            }

            remove
            {
            }
        }

        /// <inheritdoc />
        public event EventHandler Closing
        {
            add
            {
            }

            remove
            {
            }
        }

        /// <inheritdoc />
        public event EventHandler Faulted
        {
            add
            {
            }

            remove
            {
            }
        }

        /// <inheritdoc />
        public event EventHandler Opened
        {
            add
            {
            }

            remove
            {
            }
        }

        /// <inheritdoc />
        public event EventHandler Opening
        {
            add
            {
            }

            remove
            {
            }
        }

        /// <inheritdoc />
        public CommunicationState State { get; set; } = CommunicationState.Opened;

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

        /// <inheritdoc />
        public void Abort()
        {
            State = CommunicationState.Closed;
        }

        /// <inheritdoc />
        public void Close()
        {
            State = CommunicationState.Closed;
        }

        /// <inheritdoc />
        public void Close(TimeSpan timeout)
        {
            State = CommunicationState.Closed;
        }

        /// <inheritdoc />
        public void Open()
        {
            State = CommunicationState.Opened;
        }

        /// <inheritdoc />
        public void Open(TimeSpan timeout)
        {
            State = CommunicationState.Opened;
        }

        /// <inheritdoc />
        public IAsyncResult BeginClose(AsyncCallback callback, object state)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public IAsyncResult BeginClose(TimeSpan timeout, AsyncCallback callback, object state)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public IAsyncResult BeginOpen(AsyncCallback callback, object state)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public IAsyncResult BeginOpen(TimeSpan timeout, AsyncCallback callback, object state)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public void EndClose(IAsyncResult result)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public void EndOpen(IAsyncResult result)
        {
            throw new NotSupportedException();
        }
    }
}
