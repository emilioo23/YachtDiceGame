using System;
using System.Collections.Generic;
using YachtDice.Client.Logic.Game;
using YachtDice.Client.Logic.Logging;
using YachtDice.GameServiceReference;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Tells the player what happens in the game with notices in the chat, sounds and the celebration of a Yacht.
    /// </summary>
    internal sealed class MatchAnnouncer
    {
        private readonly ChatPanel _chat;
        private readonly SoundEffectPlayer _sounds;
        private readonly YachtCelebration _celebration;

        /// <summary>
        /// Initializes the announcer with the places where it tells what happens.
        /// </summary>
        /// <param name="chat">Chat where the notices are shown.</param>
        /// <param name="sounds">Player of the sounds.</param>
        /// <param name="celebration">Drawing that celebrates a Yacht.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public MatchAnnouncer(ChatPanel chat, SoundEffectPlayer sounds, YachtCelebration celebration)
        {
            _chat = chat ?? throw new ArgumentNullException(nameof(chat), LogMessages.NullDependencyMessage);
            _sounds = sounds ?? throw new ArgumentNullException(nameof(sounds), LogMessages.NullDependencyMessage);
            _celebration = celebration
                ?? throw new ArgumentNullException(nameof(celebration), LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Announces what changed between two states of the game.
        /// </summary>
        /// <param name="previous">State before the change.</param>
        /// <param name="state">State after the change.</param>
        /// <param name="eventType">What happened in the game.</param>
        public void Announce(GameState previous, GameState state, GameEventType eventType)
        {
            if (eventType == GameEventType.DiceRolled)
            {
                _sounds.Play(SoundEffect.DiceRoll);
            }
            else if (eventType == GameEventType.TurnTimedOut)
            {
                ShowPlayerNotice(Strings.Game_Chat_TurnTimedOut, previous, previous.CurrentPlayerId);
            }
            else if (eventType == GameEventType.CategoryScored)
            {
                AnnounceYachtBonus(previous, state);
                CelebrateYacht(previous, state);
            }
        }

        /// <summary>
        /// Announces the players who did not come back in time.
        /// </summary>
        /// <param name="state">State of the game.</param>
        /// <param name="playerIds">Identifiers of those players.</param>
        public void AnnounceForfeits(GameState state, IEnumerable<string> playerIds)
        {
            foreach (string playerId in playerIds)
            {
                ShowPlayerNotice(Strings.Game_Chat_PlayerForfeited, state, playerId);
            }
        }

        private void AnnounceYachtBonus(GameState previous, GameState state)
        {
            if (GameStateReader.HasNewYachtBonus(previous, state))
            {
                ShowPlayerNotice(Strings.Game_Chat_YachtBonus, previous, previous.CurrentPlayerId);
            }
        }

        private void CelebrateYacht(GameState previous, GameState state)
        {
            string scorerId = previous.CurrentPlayerId;
            CategoryScore before = GameStateReader.FindYachtScore(previous, scorerId);
            CategoryScore after = GameStateReader.FindYachtScore(state, scorerId);
            bool isFilledBefore = before != null && before.IsFilled;
            bool isCelebrationDue = after != null
                && YachtCelebrationRule.IsCelebrationDue(isFilledBefore, after.IsFilled, after.Points);

            if (isCelebrationDue)
            {
                _celebration.Play(GameStateReader.FindPlayerName(state, scorerId), after.Points);
                _sounds.Play(SoundEffect.Yacht);
            }
            else
            {
                _sounds.Play(SoundEffect.Score);
            }
        }

        private void ShowPlayerNotice(string format, GameState state, string playerId)
        {
            _chat.ShowNotice(string.Format(format, GameStateReader.FindPlayerName(state, playerId)));
        }
    }
}
