using System.ServiceModel;

namespace YachtDice.Server.Services.Callbacks
{
    /// <summary>
    /// Asks WCF whether the channel of a client is open.
    /// </summary>
    /// <typeparam name="TCallback">Callback contract that the client implements.</typeparam>
    public sealed class WcfChannelState<TCallback> : IChannelState<TCallback>
        where TCallback : class
    {
        /// <summary>
        /// Asks WCF whether the channel of the client is open.
        /// </summary>
        /// <param name="callback">Callback channel of the client.</param>
        /// <returns>True if the channel is open.</returns>
        public bool IsChannelOpen(TCallback callback)
        {
            var channel = (ICommunicationObject)callback;

            return channel.State == CommunicationState.Opened;
        }
    }
}
