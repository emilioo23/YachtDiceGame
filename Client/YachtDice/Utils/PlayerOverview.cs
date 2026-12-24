using System;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Models;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Utils
{
    /// <summary>
    /// What the menu shows about the player when it opens: the statistics, the profile, the new achievements and
    /// the match that the player left.
    /// </summary>
    public sealed class PlayerOverview
    {
        private readonly PlayerGateway _playerGateway;
        private readonly RoomListGateway _roomListGateway;

        /// <summary>
        /// Initializes the overview with the gateways that read the data.
        /// </summary>
        /// <param name="playerGateway">Connection to the service of the players.</param>
        /// <param name="roomListGateway">Connection to the list of rooms.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PlayerOverview(PlayerGateway playerGateway, RoomListGateway roomListGateway)
        {
            _playerGateway = playerGateway ?? throw new ArgumentNullException(nameof(playerGateway),
                LogMessages.NullDependencyMessage);
            _roomListGateway = roomListGateway ?? throw new ArgumentNullException(nameof(roomListGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Gets the statistics of the player.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The statistics.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<PlayerStatistics> GetStatisticsAsync(string playerName)
        {
            return await _playerGateway.GetStatisticsAsync(playerName);
        }

        /// <summary>
        /// Gets the profile of the player.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The profile.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<PlayerProfile> GetProfileAsync(string playerName)
        {
            return await _playerGateway.GetProfileAsync(playerName);
        }

        /// <summary>
        /// Shows a notice for each achievement that the player unlocked since the last time it was checked.
        /// </summary>
        /// <param name="session">Session of the player.</param>
        /// <returns>A task that finishes when the notices are shown.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task ShowNewAchievementsAsync(PlayerSession session)
        {
            await new AchievementNotifier(session, _playerGateway).CheckAsync();
        }

        /// <summary>
        /// Looks for a match in progress that the player left and can still join again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The code of the room, or an empty text if there is none.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task<string> FindPendingRoomAsync(string sessionToken)
        {
            return await _roomListGateway.FindPendingRoomAsync(sessionToken);
        }
    }
}
