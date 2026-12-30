using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.GameServiceReference;

namespace YachtDice.Mapping
{
    /// <summary>
    /// Finds what a state of the game says about one of its players.
    /// </summary>
    public static class GameStateReader
    {
        /// <summary>
        /// Finds the name of a player.
        /// </summary>
        /// <param name="state">State of the game.</param>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>Name of the player, or an empty text if the player is not in the game.</returns>
        public static string FindPlayerName(GameState state, string playerId)
        {
            Func<PlayerScorecard, bool> isSamePlayerId = player => player.PlayerId == playerId;
            PlayerScorecard card = state.Players.FirstOrDefault(isSamePlayerId);

            return card == null ? string.Empty : card.Name;
        }

        /// <summary>
        /// Finds the players who lost the connection.
        /// </summary>
        /// <param name="state">State of the game.</param>
        /// <returns>Seconds that each player who is not present has left to come back, by identifier.</returns>
        public static Dictionary<string, int> FindAbsentPlayers(GameState state)
        {
            Func<PlayerScorecard, bool> isAbsent = player => !player.IsPresent;

            return state.Players
                .Where(isAbsent)
                .ToDictionary(player => player.PlayerId, player => player.ReconnectSecondsLeft);
        }

        /// <summary>
        /// Finds the Yacht box of a player.
        /// </summary>
        /// <param name="state">State of the game.</param>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>Yacht box, or null if the player is not in the game.</returns>
        public static CategoryScore FindYachtScore(GameState state, string playerId)
        {
            Func<PlayerScorecard, bool> isSamePlayerId = player => player.PlayerId == playerId;
            PlayerScorecard card = state.Players.FirstOrDefault(isSamePlayerId);
            Func<CategoryScore, bool> isSameCategory = score => score.Category == ScoreCategory.Yacht;

            return card?.Scores.FirstOrDefault(isSameCategory);
        }

        /// <summary>
        /// Tells whether the player of the previous turn won a new bonus for another Yacht.
        /// </summary>
        /// <param name="previousState">State before the change.</param>
        /// <param name="state">State after the change.</param>
        /// <returns>True if the bonus of that player grew.</returns>
        public static bool HasNewYachtBonus(GameState previousState, GameState state)
        {
            string scorerId = previousState.CurrentPlayerId;
            Func<PlayerScorecard, bool> isScorer = player => player.PlayerId == scorerId;
            PlayerScorecard previousScorecard = previousState.Players.FirstOrDefault(isScorer);
            PlayerScorecard currentScorecard = state.Players.FirstOrDefault(isScorer);

            bool hasBothScorecards = previousScorecard != null && currentScorecard != null;

            return hasBothScorecards && currentScorecard.YachtBonus > previousScorecard.YachtBonus;
        }
    }
}
