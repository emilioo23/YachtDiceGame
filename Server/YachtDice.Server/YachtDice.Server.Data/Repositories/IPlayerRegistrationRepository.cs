using System;
using YachtDice.Server.Data.Exceptions;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations to register players and to remove the accounts that never confirmed the email.
    /// </summary>
    public interface IPlayerRegistrationRepository
    {
        /// <summary>
        /// Indicates whether the email is already registered.
        /// </summary>
        /// <param name="email">Email address to check.</param>
        /// <returns>True if a player already uses the email.</returns>
        bool EmailExists(string email);

        /// <summary>
        /// Indicates whether the username is already taken.
        /// </summary>
        /// <param name="username">Username to check.</param>
        /// <returns>True if a player already uses the username.</returns>
        bool UsernameExists(string username);

        /// <summary>
        /// Saves a new player in the database.
        /// </summary>
        /// <param name="player">Player entity to save.</param>
        void Add(Player player);

        /// <summary>
        /// Deletes the accounts that never confirmed the email and were registered before a moment, with
        /// everything that belongs to them.
        /// </summary>
        /// <param name="unverifiedState">State that the accounts without a confirmed email have.</param>
        /// <param name="registeredBefore">Accounts registered before this moment are deleted.</param>
        /// <returns>How many accounts were deleted.</returns>
        /// <exception cref="DataAccessException">The accounts could not be deleted.</exception>
        int RemoveUnverifiedAccounts(string unverifiedState, DateTime registeredBefore);
    }
}
