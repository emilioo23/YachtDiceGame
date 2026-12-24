using System.ServiceModel;

namespace YachtDice.Server.Services
{
    /// <summary>
    /// Asks WCF whether the channel of a client is open.
    /// </summary>
    /// <typeparam name="TCallback">Callback contract that the client implements.</typeparam>
    internal sealed class WcfChannelState<TCallback> : IChannelState<TCallback>
        where TCallback : class
    {
        /// <inheritdoc />
        public bool IsOpen(TCallback callback)
        {
            return ((ICommunicationObject)callback).State == CommunicationState.Opened;
        }
    }
}
