using YachtDice.Server.Services.Callbacks;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Reads the state of the channels of the tests, which do not use WCF.
    /// </summary>
    internal sealed class FakeChannelState : IChannelState<FakeCallbackChannel>
    {
        /// <inheritdoc />
        public bool IsChannelOpen(FakeCallbackChannel callback)
        {
            return callback.IsOpen;
        }
    }
}
