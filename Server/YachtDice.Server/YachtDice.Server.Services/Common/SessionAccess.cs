using System;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services.Common
{
    using LogicFriends = YachtDice.Server.Logic.Friends;
    using LogicSecurity = YachtDice.Server.Logic.Security;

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
        /// <param name="playerIdFinder">Finds the account of a name, to write who did something in the log.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public SessionAccess(LogicSecurity.ISessionRegistry sessions, LogicFriends.IPlayerIdFinder playerIdFinder)
        {
            Sessions = sessions
                ?? throw new ArgumentNullException(nameof(sessions), LogMessages.SessionAccessNullDependencyMessage);
            PlayerIdFinder = playerIdFinder
                ?? throw new ArgumentNullException(
                    nameof(playerIdFinder),
                    LogMessages.SessionAccessNullDependencyMessage);
        }

        /// <summary>
        /// Gets the sessions of the players.
        /// </summary>
        public LogicSecurity.ISessionRegistry Sessions { get; }

        /// <summary>
        /// Gets what finds the identifier of the account of a name.
        /// </summary>
        public LogicFriends.IPlayerIdFinder PlayerIdFinder { get; }
    }
}
