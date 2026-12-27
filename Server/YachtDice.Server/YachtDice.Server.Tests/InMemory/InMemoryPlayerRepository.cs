using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Keeps the players in memory so the tests do not need the database. Texts are compared ignoring the
    /// case, as a case-insensitive collation does.
    /// </summary>
    internal sealed class InMemoryPlayerRepository :
        IPlayerRegistrationRepository,
        IPlayerProfileRepository,
        IPlayerAvatarRepository,
        IPlayerStateRepository,
        IPlayerLockRepository
    {
        private const int SingleResultCount = 1;
        private const string AddFailedMessage = "The database rejected the player.";

        private readonly List<Player> _players = new List<Player>();
        private readonly HashSet<int> _playersWithTwoFactor = new HashSet<int>();
        private readonly Dictionary<int, string> _titles = new Dictionary<int, string>();
        private readonly Dictionary<int, string> _flagCodes = new Dictionary<int, string>();
        private readonly Dictionary<int, AccountLock> _locks = new Dictionary<int, AccountLock>();

        /// <summary>
        /// Gets the players saved so far.
        /// </summary>
        public IReadOnlyList<Player> Players => _players;

        /// <summary>
        /// Gets or sets a value indicating whether the next save is rejected, as the unique indexes of the
        /// database do when two players register the same email or username at the same time.
        /// </summary>
        public bool FailsOnAdd { get; set; }

        /// <summary>
        /// Gets or sets the player that another client saved just before the rejected save.
        /// </summary>
        public Player RivalPlayer { get; set; }

        /// <inheritdoc />
        public List<Player> FindByEmail(string email)
        {
            List<Player> matches = _players.Where(player => IsSameText(player.Email, email)).ToList();

            return matches;
        }

        /// <inheritdoc />
        public List<Player> FindByName(string playerName)
        {
            Func<Player, bool> hasName =
                player => IsSameText(player.DisplayName, playerName) || IsSameText(player.Username, playerName);
            List<Player> matches = _players
                .Where(hasName)
                .Take(SingleResultCount)
                .ToList();

            return matches;
        }

        /// <inheritdoc />
        public List<Player> FindByUsername(string username)
        {
            List<Player> matches = _players
                .Where(player => IsSameText(player.Username, username))
                .Take(SingleResultCount)
                .ToList();

            return matches;
        }

        /// <inheritdoc />
        public bool EmailExists(string email)
        {
            bool isRegistered = _players.Any(player => IsSameText(player.Email, email));

            return isRegistered;
        }

        /// <inheritdoc />
        public bool UsernameExists(string username)
        {
            bool isTaken = _players.Any(player => IsSameText(player.Username, username));

            return isTaken;
        }

        /// <inheritdoc />
        public void Add(Player player)
        {
            if (FailsOnAdd)
            {
                if (RivalPlayer != null)
                {
                    _players.Add(RivalPlayer);
                }

                throw new DataAccessException(AddFailedMessage);
            }

            _players.Add(player);
        }

        /// <inheritdoc />
        public bool HasTwoFactorEnabled(int playerId)
        {
            return _playersWithTwoFactor.Contains(playerId);
        }

        /// <inheritdoc />
        public void SaveTwoFactorEnabled(int playerId, bool isEnabled)
        {
            if (isEnabled)
            {
                _playersWithTwoFactor.Add(playerId);
            }
            else
            {
                _playersWithTwoFactor.Remove(playerId);
            }
        }

        /// <inheritdoc />
        public void SaveAvatar(int playerId, int avatarId)
        {
            Func<Player, bool> isSameId = candidate => candidate.Id == playerId;
            Player player = _players.First(isSameId);

            player.AvatarId = avatarId;
        }

        /// <inheritdoc />
        public void SaveUsername(int playerId, string username)
        {
            Func<Player, bool> isSameId = candidate => candidate.Id == playerId;
            Player player = _players.First(isSameId);

            player.Username = username;
            player.DisplayName = username;
            player.LastUserChange = DateTime.UtcNow;
        }

        /// <inheritdoc />
        public List<AccountLock> FindLocks(int playerId)
        {
            var locks = new List<AccountLock>();

            if (_locks.TryGetValue(playerId, out AccountLock savedLock))
            {
                locks.Add(savedLock);
            }

            return locks;
        }

        /// <inheritdoc />
        public void SaveLock(int playerId, string lockType, DateTime lockedUntil)
        {
            _locks[playerId] = new AccountLock { PlayerId = playerId, LockType = lockType, LockedUntil = lockedUntil };
        }

        /// <inheritdoc />
        public string FindTitle(int playerId)
        {
            return _titles.TryGetValue(playerId, out string title) ? title : string.Empty;
        }

        /// <inheritdoc />
        public void SaveTitle(int playerId, string title)
        {
            _titles[playerId] = title;
        }

        /// <inheritdoc />
        public string FindFlagCode(int playerId)
        {
            return _flagCodes.TryGetValue(playerId, out string flagCode) ? flagCode : string.Empty;
        }

        /// <inheritdoc />
        public void SaveFlagCode(int playerId, string flagCode)
        {
            _flagCodes[playerId] = flagCode;
        }

        /// <inheritdoc />
        public void SaveState(int playerId, string playerState)
        {
            Func<Player, bool> isSameId = candidate => candidate.Id == playerId;

            _players.First(isSameId).State = playerState;
        }

        /// <inheritdoc />
        public int RemoveUnverifiedAccounts(string unverifiedState, DateTime registeredBefore)
        {
            Func<Player, bool> isExpiredUnverified =
                player => player.State == unverifiedState && player.RegDate < registeredBefore;
            List<Player> expired = _players.Where(isExpiredUnverified).ToList();

            foreach (Player player in expired)
            {
                Delete(player.Id);
            }

            return expired.Count;
        }

        /// <inheritdoc />
        public void Delete(int playerId)
        {
            Predicate<Player> isDeleted = player => player.Id == playerId;

            _players.RemoveAll(isDeleted);
            _playersWithTwoFactor.Remove(playerId);
            _titles.Remove(playerId);
            _flagCodes.Remove(playerId);
        }

        private static bool IsSameText(string firstText, string secondText)
        {
            return string.Equals(firstText, secondText, StringComparison.OrdinalIgnoreCase);
        }
    }
}
