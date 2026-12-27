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

        /// <inheritdoc />
        public List<Player> FindByEmail(string email)
        {
            return _players.FindByEmail(email);
        }

        /// <inheritdoc />
        public List<Player> FindByName(string playerName)
        {
            return _players.FindByName(playerName);
        }

        /// <inheritdoc />
        public List<Player> FindByUsername(string username)
        {
            return _players.FindByUsername(username);
        }

        /// <inheritdoc />
        public List<PwdResetToken> FindByPlayerId(int playerId)
        {
            Func<PwdResetToken, bool> isSamePlayerId = token => token.PlayerId == playerId;
            List<PwdResetToken> matches = _tokens.Where(isSamePlayerId).ToList();

            return matches;
        }

        /// <inheritdoc />
        public void Save(PwdResetToken token)
        {
            Delete(token.PlayerId);
            _tokens.Add(token);
        }

        /// <inheritdoc />
        public void Delete(int playerId)
        {
            Predicate<PwdResetToken> isSamePlayerId = token => token.PlayerId == playerId;
            _tokens.RemoveAll(isSamePlayerId);
        }

        /// <inheritdoc />
        public void CompleteReset(int playerId, string newPasswordHash)
        {
            Func<Player, bool> isSameId = candidate => candidate.Id == playerId;
            Player player = _players.Players.First(isSameId);

            _previousPasswords.Insert(0, new PreviousPassword(playerId, player.PwdHash));
            player.PwdHash = newPasswordHash;
            Delete(playerId);
        }

        /// <inheritdoc />
        public List<DateTime> FindPasswordChangeDates(int playerId)
        {
            return FindPreviousPasswords(playerId).Select(password => password.ChangedAt).ToList();
        }

        /// <inheritdoc />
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
