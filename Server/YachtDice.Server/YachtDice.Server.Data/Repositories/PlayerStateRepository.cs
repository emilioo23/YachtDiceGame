using System;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the data access of the state of the account.
    /// </summary>
    public class PlayerStateRepository : PlayerLookup, IPlayerStateRepository
    {
        private const string EmailMethod = "Email";
        private const string ActiveStatus = "Active";
        private const string InactiveStatus = "Inactive";
        private const string NoSecretKey = "";

        /// <summary>
        /// Indicates whether the player has the two-step verification turned on.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>True if the player has an active two-step verification.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public bool HasTwoFactorEnabled(int playerId)
        {
            bool isEnabled = DatabaseOperation.Query(
                context => IsTwoFactorActive(context, playerId),
                LogMessages.TwoFactorQueryFailedMessage);

            return isEnabled;
        }

        /// <summary>
        /// Turns the two-step verification of the player on or off.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="isEnabled">True to turn it on, false to turn it off.</param>
        /// <exception cref="DataAccessException">The setting could not be saved.</exception>
        public void SaveTwoFactorEnabled(int playerId, bool isEnabled)
        {
            DatabaseOperation.Save(
                context => ApplyTwoFactorStatus(context, playerId, isEnabled),
                LogMessages.TwoFactorUpdateFailedMessage);
        }

        /// <summary>
        /// Saves the state of the account of a player, for example when the player confirms the email.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="state">New state of the account.</param>
        /// <exception cref="DataAccessException">The state could not be saved.</exception>
        public void SaveState(int playerId, string state)
        {
            DatabaseOperation.Save(context => ApplyState(context, playerId, state),
                LogMessages.StateUpdateFailedMessage);
        }

        private static bool IsTwoFactorActive(YachtDiceContext context, int playerId)
        {
            Expression<Func<TwoFactorAuth, bool>> isOfPlayer = auth => auth.PlayerId == playerId;
            Expression<Func<TwoFactorAuth, bool>> isEmailMethod = auth => auth.Method == EmailMethod;
            Expression<Func<TwoFactorAuth, bool>> hasActiveStatus = auth => auth.Status == ActiveStatus;
            bool isActive = context.TwoFactorAuth
                .Where(isOfPlayer)
                .Where(isEmailMethod)
                .Any(hasActiveStatus);

            return isActive;
        }

        private static void ApplyTwoFactorStatus(YachtDiceContext context, int playerId, bool isEnabled)
        {
            Expression<Func<TwoFactorAuth, bool>> isEmailMethodOfPlayer =
                row => row.PlayerId == playerId && row.Method == EmailMethod;
            TwoFactorAuth auth = context.TwoFactorAuth
                .FirstOrDefault(isEmailMethodOfPlayer);

            if (auth == null)
            {
                auth = new TwoFactorAuth { PlayerId = playerId, Method = EmailMethod, SecretKey = NoSecretKey };
                context.TwoFactorAuth.Add(auth);
            }

            auth.Status = isEnabled ? ActiveStatus : InactiveStatus;
        }

        private static void ApplyState(YachtDiceContext context, int playerId, string state)
        {
            Player player = context.Player.Find(playerId);

            if (player != null)
            {
                player.State = state;
            }
        }
    }
}
