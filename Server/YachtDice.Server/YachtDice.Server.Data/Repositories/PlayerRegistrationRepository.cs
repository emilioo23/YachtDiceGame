using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the data access that registers players.
    /// </summary>
    public class PlayerRegistrationRepository : IPlayerRegistrationRepository
    {
        private const int NoAccounts = 0;

        private readonly AccountEraser _accountEraser = new AccountEraser();

        /// <summary>
        /// Indicates whether the email is already registered.
        /// </summary>
        /// <param name="email">Email address to check.</param>
        /// <returns>True if a player already uses the email.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public bool EmailExists(string email)
        {
            TextGuard.RejectBlank(email, nameof(email));

            bool isRegistered = DatabaseOperation.Query(
                context => IsEmailRegistered(context, email),
                LogMessages.EmailExistsFailedMessage);

            return isRegistered;
        }

        /// <summary>
        /// Indicates whether the username is already taken.
        /// </summary>
        /// <param name="username">Username to check.</param>
        /// <returns>True if a player already uses the username.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public bool UsernameExists(string username)
        {
            TextGuard.RejectBlank(username, nameof(username));

            bool isTaken = DatabaseOperation.Query(
                context => IsUsernameTaken(context, username),
                LogMessages.UsernameExistsFailedMessage);

            return isTaken;
        }

        /// <summary>
        /// Saves a new player in the database.
        /// </summary>
        /// <param name="player">Player entity to save.</param>
        /// <exception cref="DataAccessException">The player could not be saved.</exception>
        public void Add(Player player)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player), LogMessages.NullPlayerMessage);
            }

            DatabaseOperation.Save(context => context.Player.Add(player), LogMessages.PlayerSaveFailedMessage);
        }

        /// <summary>
        /// Deletes the accounts that never confirmed the email and were registered before a moment, with
        /// everything that belongs to them, in a single transaction.
        /// </summary>
        /// <param name="unverifiedState">State that the accounts without a confirmed email have.</param>
        /// <param name="registeredBefore">Accounts registered before this moment are deleted.</param>
        /// <returns>How many accounts were deleted.</returns>
        /// <exception cref="DataAccessException">The accounts could not be deleted.</exception>
        public int RemoveUnverifiedAccounts(string unverifiedState, DateTime registeredBefore)
        {
            int removedCount = NoAccounts;

            DatabaseOperation.Save(
                context => removedCount = EraseUnverified(context, unverifiedState, registeredBefore),
                LogMessages.PlayerDeleteFailedMessage);

            return removedCount;
        }

        private int EraseUnverified(YachtDiceContext context, string unverifiedState, DateTime registeredBefore)
        {
            Expression<Func<Player, bool>> isExpiredUnverified =
                player => player.State == unverifiedState && player.RegDate < registeredBefore;
            List<int> playerIds = context.Player.Where(isExpiredUnverified).Select(player => player.Id).ToList();

            foreach (int playerId in playerIds)
            {
                _accountEraser.Erase(context, playerId);
            }

            return playerIds.Count;
        }

        private static bool IsEmailRegistered(YachtDiceContext context, string email)
        {
            Expression<Func<Player, bool>> isSameEmail = player => player.Email == email;
            bool isRegistered = context.Player.Any(isSameEmail);

            return isRegistered;
        }

        private static bool IsUsernameTaken(YachtDiceContext context, string username)
        {
            Expression<Func<Player, bool>> isSameUsername = player => player.Username == username;
            bool isTaken = context.Player.Any(isSameUsername);

            return isTaken;
        }
    }
}
