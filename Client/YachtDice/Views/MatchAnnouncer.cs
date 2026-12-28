using System;
using System.Collections.Generic;
using YachtDice.Audio;
using YachtDice.Client.Logic.Game;
using YachtDice.Client.Logic.Logging;
using YachtDice.GameServiceReference;
using YachtDice.Mapping;
using YachtDice.Resources;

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
        /// <param name="previousState">State before the change.</param>
        /// <param name="state">State after the change.</param>
        /// <param name="eventType">What happened in the game.</param>
        public void Announce(GameState previousState, GameState state, GameEventType eventType)
        {
            if (eventType == GameEventType.DiceRolled)
            {
                _sounds.Play(SoundEffect.DiceRoll);
            }
            else if (eventType == GameEventType.TurnTimedOut)
            {
                ShowPlayerNotice(Strings.Game_Chat_TurnTimedOut, previousState, previousState.CurrentPlayerId);
            }
            else if (eventType == GameEventType.CategoryScored)
            {
                AnnounceYachtBonus(previousState, state);
                CelebrateYacht(previousState, state);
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

        private void AnnounceYachtBonus(GameState previousState, GameState state)
        {
            if (GameStateReader.HasNewYachtBonus(previousState, state))
            {
                ShowPlayerNotice(Strings.Game_Chat_YachtBonus, previousState, previousState.CurrentPlayerId);
            }
        }

        private void CelebrateYacht(GameState previousState, GameState state)
        {
            string scorerId = previousState.CurrentPlayerId;
            CategoryScore previousYachtScore = GameStateReader.FindYachtScore(previousState, scorerId);
            CategoryScore currentYachtScore = GameStateReader.FindYachtScore(state, scorerId);
            bool isFilledBefore = previousYachtScore != null && previousYachtScore.IsFilled;
            bool isCelebrationDue = currentYachtScore != null
                && YachtCelebrationRule.IsCelebrationDue(
                    isFilledBefore,
                    currentYachtScore.IsFilled,
                    currentYachtScore.Points);

            if (isCelebrationDue)
            {
                _celebration.Play(GameStateReader.FindPlayerName(state, scorerId), currentYachtScore.Points);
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
