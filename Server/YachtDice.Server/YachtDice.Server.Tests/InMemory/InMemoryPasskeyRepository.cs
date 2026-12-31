using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Keeps the passkeys in memory so the tests do not need the database.
    /// </summary>
    internal sealed class InMemoryPasskeyRepository : IPasskeyRepository
    {
        private readonly InMemoryPlayerRepository _players;
        private readonly List<PasskeyRecord> _records = new List<PasskeyRecord>();
        private int _nextId = 1;

        /// <summary>
        /// Initializes the repository with the players that own the passkeys.
        /// </summary>
        /// <param name="players">Players of the test.</param>
        public InMemoryPasskeyRepository(InMemoryPlayerRepository players)
        {
            _players = players;
        }

        /// <summary>
        /// Gets the passkeys saved so far.
        /// </summary>
        public IReadOnlyList<PasskeyRecord> Records => _records;

        /// <summary>
        /// Finds a list of players matching the given email address.
        /// </summary>
        /// <param name="email">The email address to search for.</param>
        /// <returns>A list of matching players.</returns>
        public List<Player> FindByEmail(string email)
        {
            return _players.FindByEmail(email);
        }

        /// <summary>
        /// Looks for the player whose display name or username matches the given name.
        /// </summary>
        /// <param name="playerName">Display name or username to look for.</param>
        /// <returns>A list with the matching player, or an empty list if there is none.</returns>
        public List<Player> FindByName(string playerName)
        {
            return _players.FindByName(playerName);
        }

        /// <summary>
        /// Looks for the player who owns exactly the username. The display name is not considered.
        /// </summary>
        /// <param name="username">Username to look for.</param>
        /// <returns>A list with the matching player, or an empty list if there is none.</returns>
        public List<Player> FindByUsername(string username)
        {
            return _players.FindByUsername(username);
        }

        /// <summary>
        /// Looks for the passkeys of a player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The passkeys of the player; an empty list if there are none.</returns>
        public List<PasskeyRecord> FindByPlayerId(int playerId)
        {
            Func<PasskeyRecord, bool> isOfPlayer = passkeyRecord => passkeyRecord.PlayerId == playerId;

            return _records.Where(isOfPlayer).ToList();
        }

        /// <summary>
        /// Looks for the passkey that has the credential identifier.
        /// </summary>
        /// <param name="credentialId">Identifier of the credential, in base64url.</param>
        /// <returns>A list with the passkey, or an empty list if there is none.</returns>
        public List<PasskeyRecord> FindByCredentialId(string credentialId)
        {
            Func<PasskeyRecord, bool> hasCredentialId = passkeyRecord => passkeyRecord.CredentialId == credentialId;

            return _records.Where(hasCredentialId).ToList();
        }

        /// <summary>
        /// Saves a new passkey with the next identifier and the names of its owner.
        /// </summary>
        /// <param name="passkeyRecord">Passkey to save.</param>
        public void Add(PasskeyRecord passkeyRecord)
        {
            Func<Player, bool> isOwner = player => player.Id == passkeyRecord.PlayerId;
            Player owner = _players.Players.First(isOwner);

            passkeyRecord.Id = _nextId;
            passkeyRecord.PlayerDisplayName = owner.DisplayName;
            passkeyRecord.PlayerFirstName = owner.FirstName;
            _nextId++;
            _records.Add(passkeyRecord);
        }

        /// <summary>
        /// Deletes a passkey.
        /// </summary>
        /// <param name="passkeyId">Identifier of the passkey.</param>
        public void Delete(int passkeyId)
        {
            Predicate<PasskeyRecord> isDeleted = passkeyRecord => passkeyRecord.Id == passkeyId;

            _records.RemoveAll(isDeleted);
        }

        /// <summary>
        /// Saves the signature counter that the authenticator reported in its last use.
        /// </summary>
        /// <param name="passkeyId">Identifier of the passkey.</param>
        /// <param name="signCount">New value of the counter.</param>
        public void SaveSignCount(int passkeyId, long signCount)
        {
            Func<PasskeyRecord, bool> isSaved = passkeyRecord => passkeyRecord.Id == passkeyId;

            _records.First(isSaved).SignCount = signCount;
        }
    }
}
