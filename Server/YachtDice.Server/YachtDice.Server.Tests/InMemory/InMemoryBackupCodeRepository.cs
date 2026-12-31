using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Keeps the backup codes in memory so the tests do not need the database.
    /// </summary>
    internal sealed class InMemoryBackupCodeRepository : IBackupCodeRepository
    {
        private readonly List<BackupCode> _codes = new List<BackupCode>();

        /// <summary>
        /// Gets the backup codes saved so far, with their hash and status.
        /// </summary>
        public IReadOnlyList<BackupCode> Codes => _codes;

        /// <summary>
        /// Deletes the codes that the player had and saves the new ones as active.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="codeHashes">Hashes of the new codes.</param>
        public void Replace(int playerId, IEnumerable<string> codeHashes)
        {
            RemoveAll(playerId);

            foreach (string hash in codeHashes)
            {
                _codes.Add(new BackupCode { PlayerId = playerId, Code = hash, Status = BackupCodeStatus.Active });
            }
        }

        /// <summary>
        /// Marks as used the active code of the player that has the hash.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="codeHash">Hash of the code written by the player.</param>
        /// <returns>True if an active code had that hash and it was marked as used.</returns>
        public bool TryUse(int playerId, string codeHash)
        {
            Func<BackupCode, bool> isActiveMatch = backupCode =>
                IsActiveCodeOf(backupCode, playerId) && backupCode.Code == codeHash;
            BackupCode code = _codes.FirstOrDefault(isActiveMatch);
            bool isFound = code != null;

            if (isFound)
            {
                code.Status = BackupCodeStatus.Used;
            }

            return isFound;
        }

        /// <summary>
        /// Counts the codes of the player that have not been used.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The number of active codes.</returns>
        public int CountActive(int playerId)
        {
            Func<BackupCode, bool> isActive = backupCode => IsActiveCodeOf(backupCode, playerId);

            return _codes.Count(isActive);
        }

        /// <summary>
        /// Deletes every code of the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        public void RemoveAll(int playerId)
        {
            Predicate<BackupCode> isPlayerCode = backupCode => backupCode.PlayerId == playerId;

            _codes.RemoveAll(isPlayerCode);
        }

        private static bool IsActiveCodeOf(BackupCode backupCode, int playerId)
        {
            return backupCode.PlayerId == playerId && backupCode.Status == BackupCodeStatus.Active;
        }
    }
}
