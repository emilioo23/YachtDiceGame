using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Logic.Friends;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Finder of identifiers that can fail like a database that is not available.
    /// </summary>
    public class InMemoryPlayerIdFinder : IPlayerIdFinder
    {
        private const string UnavailableMessage = "The database is not available.";

        /// <summary>
        /// Gets or sets a value indicating whether the finder fails like a database that is not available.
        /// </summary>
        public bool IsBroken { get; set; }

        /// <summary>
        /// Gets or sets the identifier that the finder returns while it is not broken.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gives the chosen identifier, whatever the name is.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The identifier that the finder has.</returns>
        /// <exception cref="DataAccessException">The finder is broken.</exception>
        public int FindPlayerId(string displayName)
        {
            if (IsBroken)
            {
                throw new DataAccessException(UnavailableMessage);
            }

            return PlayerId;
        }
    }
}
