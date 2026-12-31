using YachtDice.Server.Services.Callbacks;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Reads the state of the channels of the tests, which do not use WCF.
    /// </summary>
    internal sealed class FakeChannelState : IChannelState<FakeCallbackChannel>
    {
        /// <summary>
        /// Reads whether the channel of the test is open.
        /// </summary>
        /// <param name="callback">Channel of the test.</param>
        /// <returns>True if the channel is open.</returns>
        public bool IsChannelOpen(FakeCallbackChannel callback)
        {
            return callback.IsOpen;
        }
    }
}
