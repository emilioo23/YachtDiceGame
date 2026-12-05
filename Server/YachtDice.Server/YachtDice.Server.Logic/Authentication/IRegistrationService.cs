using System;
using System.Globalization;
using YachtDice.Server.Data;

namespace YachtDice.Server.Logic.Authentication
{
    /// <summary>
    /// Defines the contract for registering new players in the system.
    /// </summary>
    public interface IRegistrationService
    {
        /// <summary>
        /// Registers a new player with the given information and password.
        /// </summary>
        /// <param name="newPlayer">The player entity containing registration data.</param>
        /// <param name="plainPassword">The player's plain text password.</param>
        /// <returns>The result of the registration attempt.</returns>
        RegistrationResult RegisterPlayer(Player newPlayer, string plainPassword);

        /// <summary>
        /// Sends the verification code to the email of a player who has just registered, so the player confirms
        /// the email right away instead of at the first login.
        /// </summary>
        /// <param name="player">The player that was registered.</param>
        /// <param name="culture">Language in which the email is written.</param>
        /// <returns>The challenge that the code answers and whether the email was delivered.</returns>
        RegistrationVerification SendVerificationCode(Player player, CultureInfo culture);

        /// <summary>
        /// Deletes the accounts that did not confirm the email in the 48 hours after they were registered.
        /// </summary>
        /// <param name="now">Current moment.</param>
        /// <returns>How many accounts were deleted.</returns>
        int RemoveUnverifiedAccounts(DateTime now);
    }
}