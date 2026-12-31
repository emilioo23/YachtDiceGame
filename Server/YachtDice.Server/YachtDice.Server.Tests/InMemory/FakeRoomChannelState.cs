using YachtDice.Server.Contracts.Rooms;
using YachtDice.Server.Services.Callbacks;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// State of the channels of the players of the tests, which each client decides.
    /// </summary>
    internal sealed class FakeRoomChannelState : IChannelState<IRoomCallback>
    {
        /// <summary>
        /// Reads whether the client of the test is still connected.
        /// </summary>
        /// <param name="callback">Client of the test.</param>
        /// <returns>True if the client is connected.</returns>
        public bool IsChannelOpen(IRoomCallback callback)
        {
            return ((FakeRoomCallback)callback).IsOpen;
        }
    }
}
