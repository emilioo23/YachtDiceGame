namespace YachtDice.Server.Services.Callbacks
{
    /// <summary>
    /// Tells whether the channel of a client can receive notifications.
    /// </summary>
    /// <typeparam name="TCallback">Callback contract that the client implements.</typeparam>
    public interface IChannelState<in TCallback>
    {
        /// <summary>
        /// Checks if the channel is open.
        /// </summary>
        /// <param name="callback">Callback channel of the client.</param>
        /// <returns>True if the channel is open.</returns>
        bool IsChannelOpen(TCallback callback);
    }
}
