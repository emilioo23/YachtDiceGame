using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the data access of the password recovery codes.
    /// </summary>
    public class PasswordResetRepository : PlayerLookup, IPasswordResetRepository
    {
        private const int PreviousPasswordsKept = 2;

        /// <summary>
        /// Looks for the recovery code saved for the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>A list with the saved code, or an empty list if the player has none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<PwdResetToken> FindByPlayerId(int playerId)
        {
            List<PwdResetToken> tokens = DatabaseOperation.Query(
                context => SelectByPlayerId(context, playerId),
                LogMessages.FindFailedMessage);

            return tokens;
        }

        /// <summary>
        /// Saves the recovery code of the player. A previous code of the same player is discarded.
        /// </summary>
        /// <param name="token">Recovery code to save, with its player, its hash and its expiration date.</param>
        /// <exception cref="ArgumentNullException">The token is null.</exception>
        /// <exception cref="ArgumentException">The hash of the token is empty.</exception>
        /// <exception cref="DataAccessException">The code could not be saved.</exception>
        public void Save(PwdResetToken token)
        {
            if (token == null)
            {
                throw new ArgumentNullException(nameof(token), LogMessages.NullTokenMessage);
            }

            TextGuard.RejectBlank(token.Token, nameof(token.Token));

            DatabaseOperation.Save(context => ReplaceToken(context, token), LogMessages.RecoveryCodeSaveFailedMessage);
        }

        /// <summary>
        /// Deletes the recovery code of the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <exception cref="DataAccessException">The code could not be deleted.</exception>
        public void Delete(int playerId)
        {
            DatabaseOperation.Save(context => RemoveTokens(context, playerId),
                LogMessages.RecoveryCodeDeleteFailedMessage);
        }

        /// <summary>
        /// Saves the new password of the player and deletes its recovery code in the same operation.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="newPasswordHash">Hash of the new password.</param>
        /// <exception cref="DataAccessException">The new password could not be saved.</exception>
        public void CompleteReset(int playerId, string newPasswordHash)
        {
            TextGuard.RejectBlank(newPasswordHash, nameof(newPasswordHash));

            DatabaseOperation.Save(
                context => ApplyNewPassword(context, playerId, newPasswordHash),
                LogMessages.CompleteFailedMessage);
        }

        /// <summary>
        /// Gets the hashes of the last passwords of the player: the current one and the ones before it that are
        /// still remembered.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The hashes, from the newest to the oldest.</returns>
        /// <exception cref="DataAccessException">The passwords could not be read.</exception>
        public List<string> FindRecentPasswordHashes(int playerId)
        {
            List<string> passwordHashes = DatabaseOperation.Query(
                context => SelectRecentHashes(context, playerId),
                LogMessages.FindFailedMessage);

            return passwordHashes;
        }

        /// <summary>
        /// Gets the moments when the player changed the password, from the newest to the oldest.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The moments in universal time, or an empty list if the password never changed.</returns>
        /// <exception cref="DataAccessException">The passwords could not be read.</exception>
        public List<DateTime> FindPasswordChangeDates(int playerId)
        {
            List<DateTime> changeDates = DatabaseOperation.Query(
                context => SelectChangeDates(context, playerId),
                LogMessages.FindFailedMessage);

            return changeDates;
        }

        private static List<PwdResetToken> SelectByPlayerId(YachtDiceContext context, int playerId)
        {
            Expression<Func<PwdResetToken, bool>> isSamePlayerId = token => token.PlayerId == playerId;
            List<PwdResetToken> tokens = context.PwdResetToken.Where(isSamePlayerId).ToList();

            return tokens;
        }

        private static void RemoveTokens(YachtDiceContext context, int playerId)
        {
            Expression<Func<PwdResetToken, bool>> isSamePlayerId = token => token.PlayerId == playerId;
            context.PwdResetToken.RemoveRange(context.PwdResetToken.Where(isSamePlayerId));
        }

        private static void ReplaceToken(YachtDiceContext context, PwdResetToken token)
        {
            RemoveTokens(context, token.PlayerId);
            context.PwdResetToken.Add(token);
        }

        private static List<DateTime> SelectChangeDates(YachtDiceContext context, int playerId)
        {
            Expression<Func<PasswordHistory, bool>> isOfPlayer = oldPassword => oldPassword.PlayerId == playerId;

            return context.PasswordHistory
                .Where(isOfPlayer)
                .OrderByDescending(oldPassword => oldPassword.ChangeDate)
                .Select(oldPassword => oldPassword.ChangeDate)
                .ToList();
        }

        private static List<string> SelectRecentHashes(YachtDiceContext context, int playerId)
        {
            Expression<Func<Player, bool>> isSameId = player => player.Id == playerId;
            Expression<Func<PasswordHistory, bool>> isOfPlayer = oldPassword => oldPassword.PlayerId == playerId;
            List<string> passwordHashes = context.Player.Where(isSameId).Select(player => player.PwdHash).ToList();

            passwordHashes.AddRange(context.PasswordHistory
                .Where(isOfPlayer)
                .OrderByDescending(oldPassword => oldPassword.ChangeDate)
                .Take(PreviousPasswordsKept)
                .Select(oldPassword => oldPassword.PwdHash));

            return passwordHashes;
        }

        private static void ApplyNewPassword(YachtDiceContext context, int playerId, string newPasswordHash)
        {
            Expression<Func<Player, bool>> isSameId = candidate => candidate.Id == playerId;
            Player player = context.Player.First(isSameId);

            RememberPassword(context, playerId, player.PwdHash);
            player.PwdHash = newPasswordHash;
            RemoveTokens(context, playerId);
        }

        private static void RememberPassword(YachtDiceContext context, int playerId, string oldPasswordHash)
        {
            Expression<Func<PasswordHistory, bool>> isOfPlayer = oldPassword => oldPassword.PlayerId == playerId;
            List<PasswordHistory> outdatedPasswords = context.PasswordHistory
                .Where(isOfPlayer)
                .OrderByDescending(oldPassword => oldPassword.ChangeDate)
                .Skip(PreviousPasswordsKept - 1)
                .ToList();

            context.PasswordHistory.RemoveRange(outdatedPasswords);
            context.PasswordHistory.Add(new PasswordHistory
            {
                PlayerId = playerId,
                PwdHash = oldPasswordHash,
                ChangeDate = DateTime.UtcNow
            });
        }
    }
}
