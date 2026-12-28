using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;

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
            Player host = FindAccount(hostName);
            Player targetPlayer = FindAccount(targetName);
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
            Player player = FindAccount(displayName);
            var history = new List<KickHistoryEntry>();

            if (player != null)
            {
                history = _kickLogRepository.FindByPlayer(player.Id, MaxHistoryEntries).Select(ToEntry).ToList();
            }

            return history;
        }

        private static KickHistoryEntry ToEntry(KickLogRecord record)
        {
            var kickEntry = new KickHistoryEntry
            {
                HostName = record.HostName,
                TargetName = record.TargetName,
                RoomCode = record.RoomCode,
                Date = record.Date
            };

            return kickEntry;
        }

        private Player FindAccount(string displayName)
        {
            Player player = null;

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                player = _playerLookup.FindByName(displayName).FirstOrDefault();
            }

            return player;
        }
    }
}
