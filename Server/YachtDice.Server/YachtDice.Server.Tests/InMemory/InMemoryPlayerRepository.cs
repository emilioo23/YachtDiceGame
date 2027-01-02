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

        /// <summary>
        /// Finds a list of players matching the given email address.
        /// </summary>
        /// <param name="email">The email address to search for.</param>
        /// <returns>A list of matching players.</returns>
        public List<Player> FindByEmail(string email)
        {
            List<Player> matches = _players.Where(player => IsSameText(player.Email, email)).ToList();

            return matches;
        }

        /// <summary>
        /// Looks for the player whose display name or username matches the given name.
        /// </summary>
        /// <param name="playerName">Display name or username to look for.</param>
        /// <returns>A list with the matching player, or an empty list if there is none.</returns>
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

        /// <summary>
        /// Looks for the player who owns exactly the username. The display name is not considered.
        /// </summary>
        /// <param name="username">Username to look for.</param>
        /// <returns>A list with the matching player, or an empty list if there is none.</returns>
        public List<Player> FindByUsername(string username)
        {
            List<Player> matches = _players
                .Where(player => IsSameText(player.Username, username))
                .Take(SingleResultCount)
                .ToList();

            return matches;
        }

        /// <summary>
        /// Indicates whether the email is already registered.
        /// </summary>
        /// <param name="email">Email address to check.</param>
        /// <returns>True if a player already uses the email.</returns>
        public bool EmailExists(string email)
        {
            bool isRegistered = _players.Any(player => IsSameText(player.Email, email));

            return isRegistered;
        }

        /// <summary>
        /// Indicates whether the username is already taken.
        /// </summary>
        /// <param name="username">Username to check.</param>
        /// <returns>True if a player already uses the username.</returns>
        public bool UsernameExists(string username)
        {
            bool isTaken = _players.Any(player => IsSameText(player.Username, username));

            return isTaken;
        }

        /// <summary>
        /// Saves a new player in memory, unless the next save has to be rejected.
        /// </summary>
        /// <param name="player">Player to save.</param>
        /// <exception cref="DataAccessException">The save was rejected.</exception>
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

        /// <summary>
        /// Indicates whether the player has the two-step verification turned on.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>True if the player has an active two-step verification.</returns>
        public bool HasTwoFactorEnabled(int playerId)
        {
            return _playersWithTwoFactor.Contains(playerId);
        }

        /// <summary>
        /// Turns the two-step verification of the player on or off.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="isEnabled">True to turn it on, false to turn it off.</param>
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

        /// <summary>
        /// Saves the avatar that the player chose.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="avatarId">Identifier of the avatar the player will use from now on.</param>
        public void SaveAvatar(int playerId, int avatarId)
        {
            Func<Player, bool> isSameId = candidate => candidate.Id == playerId;
            Player player = _players.First(isSameId);

            player.AvatarId = avatarId;
        }

        /// <summary>
        /// Saves the new username of a player, which is also the name that the other players see.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="username">New username of the player.</param>
        public void SaveUsername(int playerId, string username)
        {
            Func<Player, bool> isSameId = candidate => candidate.Id == playerId;
            Player player = _players.First(isSameId);

            player.Username = username;
            player.DisplayName = username;
            player.LastUserChange = DateTime.UtcNow;
        }

        /// <summary>
        /// Finds the lock that the login of a player has.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved lock, or an empty list if the account was never locked.</returns>
        public List<AccountLock> FindLocks(int playerId)
        {
            var locks = new List<AccountLock>();

            if (_locks.TryGetValue(playerId, out AccountLock savedLock))
            {
                locks.Add(savedLock);
            }

            return locks;
        }

        /// <summary>
        /// Saves the lock of the login of a player, replacing the previous one.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="lockType">Kind of lock.</param>
        /// <param name="lockedUntil">Moment, in UTC, when the lock ends.</param>
        public void SaveLock(int playerId, string lockType, DateTime lockedUntil)
        {
            _locks[playerId] = new AccountLock { PlayerId = playerId, LockType = lockType, LockedUntil = lockedUntil };
        }

        /// <summary>
        /// Finds the title that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved title, or an empty text if the player never chose one.</returns>
        public string FindTitle(int playerId)
        {
            return _titles.TryGetValue(playerId, out string title) ? title : string.Empty;
        }

        /// <summary>
        /// Saves the title that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="title">Title to save.</param>
        public void SaveTitle(int playerId, string title)
        {
            _titles[playerId] = title;
        }

        /// <summary>
        /// Finds the code of the country flag that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The saved code, or an empty text if the player never chose a flag.</returns>
        public string FindFlagCode(int playerId)
        {
            return _flagCodes.TryGetValue(playerId, out string flagCode) ? flagCode : string.Empty;
        }

        /// <summary>
        /// Saves the code of the country flag that the player chose to show in the profile.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="flagCode">Code of the country, or an empty text to remove the flag.</param>
        public void SaveFlagCode(int playerId, string flagCode)
        {
            _flagCodes[playerId] = flagCode;
        }

        /// <summary>
        /// Saves the state of the account of a player, for example when the player confirms the email.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="playerState">New state of the account.</param>
        public void SaveState(int playerId, string playerState)
        {
            Func<Player, bool> isSameId = candidate => candidate.Id == playerId;

            _players.First(isSameId).State = playerState;
        }

        /// <summary>
        /// Deletes the accounts that never confirmed the email and were registered before a moment.
        /// </summary>
        /// <param name="unverifiedState">State that the accounts without a confirmed email have.</param>
        /// <param name="registeredBefore">Accounts registered before this moment are deleted.</param>
        /// <returns>How many accounts were deleted.</returns>
        public int RemoveUnverifiedAccounts(string unverifiedState, DateTime registeredBefore)
        {
            Func<Player, bool> isExpiredUnverified =
                player => player.State == unverifiedState && player.RegistrationDate < registeredBefore;
            List<Player> expired = _players.Where(isExpiredUnverified).ToList();

            foreach (Player player in expired)
            {
                Delete(player.Id);
            }

            return expired.Count;
        }

        /// <summary>
        /// Deletes the player with the two-step verification, the title and the flag that were saved.
        /// </summary>
        /// <param name="playerId">Identifier of the player to delete.</param>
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
