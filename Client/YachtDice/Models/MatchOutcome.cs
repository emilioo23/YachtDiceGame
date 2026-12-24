using System;
using System.Collections.Generic;
using YachtDice.Client.Logic.Game;
using YachtDice.Client.Logic.Logging;

namespace YachtDice.Models
{
    /// <summary>
    /// How a match ended for the player who uses this computer.
    /// </summary>
    public sealed class MatchOutcome
    {
        /// <summary>
        /// Initializes the outcome of a match.
        /// </summary>
        /// <param name="standings">Players ordered from the first place to the last one.</param>
        /// <param name="playerId">Identifier of the local player in the game.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public MatchOutcome(IReadOnlyList<FinalPlace> standings, string playerId)
        {
            Standings = standings ?? throw new ArgumentNullException(nameof(standings),
                LogMessages.NullStandingsMessage);
            PlayerId = playerId ?? throw new ArgumentNullException(nameof(playerId),
                LogMessages.NullPlayerIdMessage);
        }

        /// <summary>
        /// Gets the players ordered from the first place to the last one.
        /// </summary>
        public IReadOnlyList<FinalPlace> Standings { get; }

        /// <summary>
        /// Gets the identifier of the local player in the game.
        /// </summary>
        public string PlayerId { get; }
    }
}
