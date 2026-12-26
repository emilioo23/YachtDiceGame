using System;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Logic.Friends;
using YachtDice.Server.Logic.Security;

namespace YachtDice.Server.Services
{
    /// <summary>
    /// What every service needs to know who calls: the sessions of the players and the accounts of their names.
    /// </summary>
    public sealed class SessionAccess
    {
        /// <summary>
        /// Initializes the access with the parts that every service shares.
        /// </summary>
        /// <param name="sessions">
        /// Sessions of the players. Every service shares the same ones, so a token works in all of them.
        /// </param>
        /// <param name="playerIds">Finds the account of a name, to write who did something in the log.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public SessionAccess(SessionRegistry sessions, IPlayerIdFinder playerIds)
        {
            Sessions = sessions
                ?? throw new ArgumentNullException(nameof(sessions), LogMessages.SessionAccessNullDependencyMessage);
            PlayerIds = playerIds
                ?? throw new ArgumentNullException(nameof(playerIds), LogMessages.SessionAccessNullDependencyMessage);
        }

        /// <summary>
        /// Gets the sessions of the players.
        /// </summary>
        public SessionRegistry Sessions { get; }

        /// <summary>
        /// Gets what finds the identifier of the account of a name.
        /// </summary>
        public IPlayerIdFinder PlayerIds { get; }
    }
}
