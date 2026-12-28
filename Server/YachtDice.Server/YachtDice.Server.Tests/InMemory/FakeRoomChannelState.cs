using YachtDice.Server.Contracts.Rooms;
using YachtDice.Server.Services;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// State of the channels of the players of the tests, which are always connected.
    /// </summary>
    internal sealed class FakeRoomChannelState : IChannelState<IRoomCallback>
    {
        /// <inheritdoc />
        public bool IsChannelOpen(IRoomCallback callback)
        {
            return true;
        }
    }
}
