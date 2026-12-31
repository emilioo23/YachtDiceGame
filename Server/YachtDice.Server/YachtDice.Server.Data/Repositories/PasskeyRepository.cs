using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the data access of the passkeys.
    /// </summary>
    public class PasskeyRepository : PlayerLookup, IPasskeyRepository
    {
        /// <summary>
        /// Looks for the passkeys of a player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The passkeys of the player; an empty list if there are none.</returns>
        /// <exception cref="DataAccessException">The passkeys could not be read.</exception>
        public List<PasskeyRecord> FindByPlayerId(int playerId)
        {
            List<PasskeyRecord> passkeys = DatabaseOperation.Query(
                context => SelectByPlayerId(context, playerId),
                LogMessages.PasskeyQueryFailedMessage);

            return passkeys;
        }

        /// <summary>
        /// Looks for the passkey that has the credential identifier.
        /// </summary>
        /// <param name="credentialId">Identifier of the credential, in base64url.</param>
        /// <returns>A list with the passkey, or an empty list if there is none.</returns>
        /// <exception cref="DataAccessException">The passkey could not be read.</exception>
        public List<PasskeyRecord> FindByCredentialId(string credentialId)
        {
            TextGuard.RejectBlank(credentialId, nameof(credentialId));

            List<PasskeyRecord> passkeys = DatabaseOperation.Query(
                context => SelectByCredentialId(context, credentialId),
                LogMessages.PasskeyQueryFailedMessage);

            return passkeys;
        }

        /// <summary>
        /// Saves a new passkey.
        /// </summary>
        /// <param name="passkeyRecord">Passkey to save.</param>
        /// <exception cref="ArgumentNullException">The passkey is null.</exception>
        /// <exception cref="DataAccessException">The passkey could not be saved.</exception>
        public void Add(PasskeyRecord passkeyRecord)
        {
            if (passkeyRecord == null)
            {
                throw new ArgumentNullException(nameof(passkeyRecord), LogMessages.NullRecordMessage);
            }

            DatabaseOperation.Save(context => context.Passkey.Add(CreateEntity(passkeyRecord)),
                LogMessages.PasskeyUpdateFailedMessage);
        }

        /// <summary>
        /// Saves the signature counter that the authenticator reported in its last use.
        /// </summary>
        /// <param name="passkeyId">Identifier of the passkey.</param>
        /// <param name="signCount">New value of the counter.</param>
        /// <exception cref="DataAccessException">The counter could not be saved.</exception>
        public void SaveSignCount(int passkeyId, long signCount)
        {
            DatabaseOperation.Save(context => UpdateSignCount(context, passkeyId, signCount),
                LogMessages.PasskeyUpdateFailedMessage);
        }

        /// <summary>
        /// Deletes a passkey.
        /// </summary>
        /// <param name="passkeyId">Identifier of the passkey.</param>
        public void Delete(int passkeyId)
        {
            DatabaseOperation.Save(context => RemoveEntity(context, passkeyId), LogMessages.PasskeyUpdateFailedMessage);
        }

        private static void RemoveEntity(YachtDiceContext context, int passkeyId)
        {
            Expression<Func<Passkey, bool>> isPasskey = passkey => passkey.Id == passkeyId;
            Passkey savedPasskey = context.Passkey.Where(isPasskey).FirstOrDefault();

            if (savedPasskey != null)
            {
                context.Passkey.Remove(savedPasskey);
            }
        }

        private static List<PasskeyRecord> SelectByPlayerId(YachtDiceContext context, int playerId)
        {
            Expression<Func<Passkey, bool>> isPlayerKey = passkey => passkey.PlayerId == playerId;

            return SelectRecords(context, isPlayerKey);
        }

        private static List<PasskeyRecord> SelectByCredentialId(YachtDiceContext context, string credentialId)
        {
            Expression<Func<Passkey, bool>> hasCredential = passkey => passkey.CredentialId == credentialId;

            return SelectRecords(context, hasCredential);
        }

        private static List<PasskeyRecord> SelectRecords(
            YachtDiceContext context,
            Expression<Func<Passkey, bool>> isWantedPasskey)
        {
            return context.Passkey
                .Include(passkey => passkey.Player)
                .Where(isWantedPasskey)
                .ToList()
                .Select(ToRecord)
                .ToList();
        }

        private static void UpdateSignCount(YachtDiceContext context, int passkeyId, long signCount)
        {
            Expression<Func<Passkey, bool>> isPasskey = passkey => passkey.Id == passkeyId;
            Passkey savedPasskey = context.Passkey.Where(isPasskey).FirstOrDefault();

            if (savedPasskey != null)
            {
                savedPasskey.SignCount = signCount;
            }
        }

        private static Passkey CreateEntity(PasskeyRecord passkeyRecord)
        {
            var passkey = new Passkey
            {
                PlayerId = passkeyRecord.PlayerId,
                CredentialId = passkeyRecord.CredentialId,
                PublicKey = passkeyRecord.PublicKey,
                SignCount = passkeyRecord.SignCount,
                DeviceName = passkeyRecord.DeviceName
            };

            return passkey;
        }

        private static PasskeyRecord ToRecord(Passkey savedPasskey)
        {
            var passkeyRecord = new PasskeyRecord
            {
                Id = savedPasskey.Id,
                PlayerId = savedPasskey.PlayerId,
                CredentialId = savedPasskey.CredentialId,
                PublicKey = savedPasskey.PublicKey,
                SignCount = savedPasskey.SignCount,
                DeviceName = savedPasskey.DeviceName,
                PlayerDisplayName = savedPasskey.Player.DisplayName,
                PlayerFirstName = savedPasskey.Player.FirstName
            };

            return passkeyRecord;
        }
    }
}
