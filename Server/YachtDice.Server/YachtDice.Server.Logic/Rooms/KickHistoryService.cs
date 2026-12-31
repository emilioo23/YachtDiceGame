using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Players;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Saves the expulsions that the hosts make and shows each player the expulsions where they took part. An
    /// expulsion is only saved when both players have an account, because a guest has no history.
    /// </summary>
    public class KickHistoryService : IKickHistoryService
    {
        private const int MaxHistoryEntries = 20;

        private readonly IPlayerLookup _playerLookup;
        private readonly IKickLogRepository _kickLogRepository;

        /// <summary>
        /// Initializes the service with the repositories it needs.
        /// </summary>
        /// <param name="playerLookup">Repository used to find the accounts by their name.</param>
        /// <param name="kickLogRepository">Repository where the expulsions are saved.</param>
        /// <exception cref="ArgumentNullException">Any of the repositories is null.</exception>
        public KickHistoryService(IPlayerLookup playerLookup, IKickLogRepository kickLogRepository)
        {
            _playerLookup = playerLookup
                ?? throw new ArgumentNullException(nameof(playerLookup),
                    LogMessages.KickHistoryNullDependencyMessage);
            _kickLogRepository = kickLogRepository
                ?? throw new ArgumentNullException(nameof(kickLogRepository),
                    LogMessages.KickHistoryNullDependencyMessage);
        }

        /// <summary>
        /// Saves an expulsion if both players have an account.
        /// </summary>
        /// <param name="roomCode">Code of the room where it happened.</param>
        /// <param name="hostName">Name of the host who expelled the player.</param>
        /// <param name="targetName">Name of the player who was expelled.</param>
        /// <returns>True if the expulsion was saved; false if one of them is a guest.</returns>
        public bool Record(string roomCode, string hostName, string targetName)
        {
            Player host = PlayerSearch.FindByName(_playerLookup, hostName);
            Player targetPlayer = PlayerSearch.FindByName(_playerLookup, targetName);
            bool areRegistered = host != null && targetPlayer != null;

            if (areRegistered)
            {
                _kickLogRepository.Add(new KickLog
                {
                    HostId = host.Id,
                    TargetId = targetPlayer.Id,
                    RoomCode = roomCode,
                    Date = DateTime.UtcNow
                });
            }

            return areRegistered;
        }

        /// <summary>
        /// Gets the latest expulsions where the player was the host or the expelled player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The expulsions from the newest to the oldest, or an empty list if there is none.</returns>
        public List<KickHistoryEntry> GetHistory(string displayName)
        {
            Player player = PlayerSearch.FindByName(_playerLookup, displayName);
            var kickHistory = new List<KickHistoryEntry>();

            if (player != null)
            {
                kickHistory = _kickLogRepository.FindByPlayerId(player.Id, MaxHistoryEntries).Select(ToEntry).ToList();
            }

            return kickHistory;
        }

        private static KickHistoryEntry ToEntry(KickLogRecord kickRecord)
        {
            var kickEntry = new KickHistoryEntry
            {
                HostName = kickRecord.HostName,
                TargetName = kickRecord.TargetName,
                RoomCode = kickRecord.RoomCode,
                Date = kickRecord.Date
            };

            return kickEntry;
        }
    }
}
