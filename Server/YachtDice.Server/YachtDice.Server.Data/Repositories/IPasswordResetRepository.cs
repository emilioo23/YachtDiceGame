using System;
using System.Collections.Generic;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations for the password recovery codes and the search of players.
    /// </summary>
    public interface IPasswordResetRepository : IPlayerLookup
    {
        /// <summary>
        /// Looks for the recovery code saved for the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>A list with the saved code, or an empty list if the player has none.</returns>
        List<PwdResetToken> FindByPlayerId(int playerId);

        /// <summary>
        /// Saves the recovery code of the player. A previous code of the same player is discarded.
        /// </summary>
        /// <param name="token">Recovery code to save, with its player, its hash and its expiration date.</param>
        void Save(PwdResetToken token);

        /// <summary>
        /// Deletes the recovery code of the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        void Delete(int playerId);

        /// <summary>
        /// Saves the new password of the player and deletes its recovery code in the same operation.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="newPasswordHash">Hash of the new password.</param>
        void CompleteReset(int playerId, string newPasswordHash);

        /// <summary>
        /// Gets the hashes of the last passwords of the player: the current one and the ones before it that are
        /// still remembered.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The hashes, from the newest to the oldest.</returns>
        List<string> FindRecentPasswordHashes(int playerId);

        /// <summary>
        /// Gets the moments when the player changed the password, from the newest to the oldest.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The moments in universal time, or an empty list if the password never changed.</returns>
        List<DateTime> FindPasswordChangeDates(int playerId);
    }
}
