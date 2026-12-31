using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Keeps the password recovery codes in memory so the tests do not need the database. The new password is
    /// saved in the players of the in-memory repository it receives.
    /// </summary>
    internal sealed class InMemoryPasswordResetRepository : IPasswordResetRepository
    {
        private const int PreviousPasswordsKept = 2;

        private readonly InMemoryPlayerRepository _players;
        private readonly List<PwdResetToken> _tokens = new List<PwdResetToken>();
        private readonly List<PreviousPassword> _previousPasswords = new List<PreviousPassword>();

        /// <summary>
        /// Initializes the repository with the players whose password can change.
        /// </summary>
        /// <param name="players">In-memory players of the test.</param>
        public InMemoryPasswordResetRepository(InMemoryPlayerRepository players)
        {
            _players = players;
        }

        /// <summary>
        /// Gets the recovery codes saved so far.
        /// </summary>
        public IReadOnlyList<PwdResetToken> Tokens => _tokens;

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
        /// Looks for the recovery code saved for the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>A list with the saved code, or an empty list if the player has none.</returns>
        public List<PwdResetToken> FindByPlayerId(int playerId)
        {
            Func<PwdResetToken, bool> isSamePlayerId = token => token.PlayerId == playerId;
            List<PwdResetToken> matches = _tokens.Where(isSamePlayerId).ToList();

            return matches;
        }

        /// <summary>
        /// Saves the recovery code of the player. A previous code of the same player is discarded.
        /// </summary>
        /// <param name="token">Recovery code to save, with its player, its hash and its expiration date.</param>
        public void Save(PwdResetToken token)
        {
            Delete(token.PlayerId);
            _tokens.Add(token);
        }

        /// <summary>
        /// Deletes the recovery code of the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        public void Delete(int playerId)
        {
            Predicate<PwdResetToken> isSamePlayerId = token => token.PlayerId == playerId;
            _tokens.RemoveAll(isSamePlayerId);
        }

        /// <summary>
        /// Saves the new password of the player and deletes its recovery code in the same operation.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="newPasswordHash">Hash of the new password.</param>
        public void CompleteReset(int playerId, string newPasswordHash)
        {
            Func<Player, bool> isSameId = candidate => candidate.Id == playerId;
            Player player = _players.Players.First(isSameId);

            _previousPasswords.Insert(0, new PreviousPassword(playerId, player.PwdHash));
            player.PwdHash = newPasswordHash;
            Delete(playerId);
        }

        /// <summary>
        /// Gets the moments when the player changed the password, from the newest to the oldest.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The moments in universal time, or an empty list if the password never changed.</returns>
        public List<DateTime> FindPasswordChangeDates(int playerId)
        {
            return FindPreviousPasswords(playerId).Select(password => password.ChangedAt).ToList();
        }

        /// <summary>
        /// Gets the hashes of the last passwords of the player: the current one and the ones before it that are
        /// still remembered.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The hashes, from the newest to the oldest.</returns>
        public List<string> FindRecentPasswordHashes(int playerId)
        {
            Func<Player, bool> isSameId = player => player.Id == playerId;
            var hashes = new List<string> { _players.Players.First(isSameId).PwdHash };

            hashes.AddRange(FindPreviousPasswords(playerId)
                .Select(password => password.Hash)
                .Take(PreviousPasswordsKept));

            return hashes;
        }

        private IEnumerable<PreviousPassword> FindPreviousPasswords(int playerId)
        {
            Func<PreviousPassword, bool> isOfPlayer = password => password.PlayerId == playerId;

            return _previousPasswords.Where(isOfPlayer);
        }

        private sealed class PreviousPassword
        {
            public PreviousPassword(int playerId, string hash)
            {
                PlayerId = playerId;
                Hash = hash;
                ChangedAt = DateTime.UtcNow;
            }

            public int PlayerId { get; }

            public string Hash { get; }

            public DateTime ChangedAt { get; }
        }
    }
}
