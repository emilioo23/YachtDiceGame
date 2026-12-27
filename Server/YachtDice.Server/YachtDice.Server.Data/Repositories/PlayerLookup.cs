using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Finds the accounts of the players with Entity Framework.
    /// </summary>
    public class PlayerLookup : IPlayerLookup
    {
        private const int SingleResultCount = 1;

        /// <summary>
        /// Finds a list of players matching the given email address.
        /// </summary>
        /// <param name="email">The email address to search for.</param>
        /// <returns>A list of matching players.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<Player> FindByEmail(string email)
        {
            TextGuard.RejectBlank(email, nameof(email));

            List<Player> players = DatabaseOperation.Query(
                context => SelectByEmail(context, email),
                LogMessages.FindByEmailFailedMessage);

            return players;
        }

        /// <summary>
        /// Looks for the player whose display name or username matches the given name.
        /// </summary>
        /// <param name="playerName">Display name or username to look for.</param>
        /// <returns>A list with the matching player, or an empty list if there is none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<Player> FindByName(string playerName)
        {
            TextGuard.RejectBlank(playerName, nameof(playerName));

            List<Player> players = DatabaseOperation.Query(
                context => SelectByName(context, playerName),
                LogMessages.FindByNameFailedMessage);

            return players;
        }

        /// <summary>
        /// Looks for the player who owns exactly the username. The display name is not considered.
        /// </summary>
        /// <param name="username">Username to look for.</param>
        /// <returns>A list with the matching player, or an empty list if there is none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<Player> FindByUsername(string username)
        {
            TextGuard.RejectBlank(username, nameof(username));

            List<Player> players = DatabaseOperation.Query(
                context => SelectByUsername(context, username),
                LogMessages.FindByUsernameFailedMessage);

            return players;
        }

        private static List<Player> SelectByEmail(YachtDiceContext context, string email)
        {
            Expression<Func<Player, bool>> isSameEmail = player => player.Email == email;
            List<Player> players = context.Player.Where(isSameEmail).ToList();

            return players;
        }

        private static List<Player> SelectByName(YachtDiceContext context, string playerName)
        {
            Expression<Func<Player, bool>> hasName =
                player => player.DisplayName == playerName || player.Username == playerName;
            List<Player> players = context.Player
                .Where(hasName)
                .Take(SingleResultCount)
                .ToList();

            return players;
        }

        private static List<Player> SelectByUsername(YachtDiceContext context, string username)
        {
            Expression<Func<Player, bool>> isSameUsername = player => player.Username == username;
            List<Player> players = context.Player
                .Where(isSameUsername)
                .Take(SingleResultCount)
                .ToList();

            return players;
        }
    }
}
