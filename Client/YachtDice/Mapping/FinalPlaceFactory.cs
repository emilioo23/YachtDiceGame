using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Client.Logic.Game;
using YachtDice.GameServiceReference;
using YachtDice.Models;

namespace YachtDice.Mapping
{
    /// <summary>
    /// Creates the places of a finished game from the scorecards that the server sends.
    /// </summary>
    public static class FinalPlaceFactory
    {
        /// <summary>
        /// Creates one place per player, still without order.
        /// </summary>
        /// <param name="state">Last state of the game.</param>
        /// <param name="players">Players of the game, who tell which ones have an account.</param>
        /// <returns>Places of the players.</returns>
        public static List<FinalPlace> Create(GameState state, IReadOnlyList<GamePlayer> players)
        {
            Func<PlayerScorecard, FinalPlace> createFinalPlace =
                card => CreateFinalPlace(card, IsRegisteredPlayer(card.PlayerId, players));

            return state.Players.Select(createFinalPlace).ToList();
        }

        private static bool IsRegisteredPlayer(string playerId, IReadOnlyList<GamePlayer> players)
        {
            Func<GamePlayer, bool> isRegisteredPlayer = player => player.Id == playerId && player.IsRegistered;

            return players.Any(isRegisteredPlayer);
        }

        private static FinalPlace CreateFinalPlace(PlayerScorecard card, bool isRegistered)
        {
            var finalPlace = new FinalPlace(card.PlayerId, card.Name, card.Total)
            {
                IsRegistered = isRegistered,
                HasLeft = !card.IsPresent,
                ExperienceGained = card.ExperienceGained,
                UpperSubtotal = card.UpperSubtotal,
                UpperBonus = card.UpperBonus,
                YachtBonus = card.YachtBonus
            };

            return finalPlace;
        }
    }
}
