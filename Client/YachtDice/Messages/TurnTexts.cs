using System.Collections.Generic;
using YachtDice.Client.Logic.Game;
using YachtDice.GameServiceReference;
using YachtDice.Mapping;
using YachtDice.Resources;

namespace YachtDice.Messages
{
    /// <summary>
    /// Texts that tell the player whose turn it is and what can be done in it.
    /// </summary>
    public static class TurnTexts
    {
        /// <summary>
        /// Rolls that a player has in each turn.
        /// </summary>
        public const int MaxRolls = 3;

        /// <summary>
        /// Gets the title of the turn.
        /// </summary>
        /// <param name="state">State of the game.</param>
        /// <param name="phase">Phase of the turn for the player who sees the text.</param>
        /// <returns>Text for the top of the game.</returns>
        public static string GetTurnText(GameState state, TurnPhase phase)
        {
            string currentPlayerName = GameStateReader.FindPlayerName(state, state.CurrentPlayerId);
            var texts = new Dictionary<TurnPhase, string>
            {
                { TurnPhase.Finished, Strings.Game_Topbar_GameOver },
                { TurnPhase.Paused, Strings.Game_Topbar_Paused },
                { TurnPhase.LocalTurn, Strings.Game_Topbar_YourTurn },
                { TurnPhase.OpponentTurn, string.Format(Strings.Game_Topbar_TurnOf, currentPlayerName) }
            };

            return texts[phase];
        }

        /// <summary>
        /// Gets the help for the next move.
        /// </summary>
        /// <param name="state">State of the game.</param>
        /// <param name="phase">Phase of the turn for the player who sees the text.</param>
        /// <returns>Text under the dice, or an empty text if there is nothing to say.</returns>
        public static string GetHintText(GameState state, TurnPhase phase)
        {
            string currentPlayerName = GameStateReader.FindPlayerName(state, state.CurrentPlayerId);
            TurnHint hint = TurnPhaseResolver.ResolveHint(phase, state.RollsLeft, MaxRolls);
            var texts = new Dictionary<TurnHint, string>
            {
                { TurnHint.None, string.Empty },
                { TurnHint.PressRoll, Strings.Game_Dice_HintPress },
                { TurnHint.ChooseOrRoll, Strings.Game_Dice_HintChoose },
                { TurnHint.PickBox, Strings.Game_Dice_HintPickBox },
                { TurnHint.WaitOpponent, string.Format(Strings.Game_Dice_HintOpponent, currentPlayerName) }
            };

            return texts[hint];
        }
    }
}
