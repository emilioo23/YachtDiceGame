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
        private readonly List<string> _previousHashes = new List<string>();
        private readonly List<DateTime> _changeDates = new List<DateTime>();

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
        public List<Player> FindByName(string name)
        {
            return _players.FindByName(name);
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
            Func<Player, bool> isSameId = row => row.Id == playerId;
            Player player = _players.Players.First(isSameId);

            _previousHashes.Insert(0, player.PwdHash);
            _changeDates.Insert(0, DateTime.UtcNow);
            player.PwdHash = newPasswordHash;
            Delete(playerId);
        }

        /// <inheritdoc />
        public List<DateTime> FindPasswordChangeDates(int playerId)
        {
            return _changeDates.ToList();
        }

        /// <inheritdoc />
        public List<string> FindRecentPasswordHashes(int playerId)
        {
            Func<Player, bool> isSameId = row => row.Id == playerId;
            var hashes = new List<string> { _players.Players.First(isSameId).PwdHash };

            hashes.AddRange(_previousHashes.Take(PreviousPasswordsKept));

            return hashes;
        }
    }
}
