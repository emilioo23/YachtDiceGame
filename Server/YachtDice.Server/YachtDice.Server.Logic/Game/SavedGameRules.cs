using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Rules that a saved game must follow to be restored. The data of a saved game is read from the database,
    /// where someone could change it by hand, so the server does not trust it until it follows these rules.
    /// </summary>
    public static class SavedGameRules
    {
        private const int NoRolls = 0;
        private const int NoBonuses = 0;
        private const int NoPoints = 0;
        private const int MinimumPlayers = 1;

        /// <summary>
        /// Tells whether a saved game has data that the game can really have: a speed that exists or no speed,
        /// which means the normal one, at least one player, a number of rolls from zero to the most that a turn
        /// allows, five dice that show a face from one to six once the player rolled, and, for each player,
        /// a name and points and bonuses inside what the scorecard allows.
        /// </summary>
        /// <param name="checkpointRecord">The saved game to check.</param>
        /// <returns>True if the game can be restored, false if its data is not valid.</returns>
        /// <exception cref="ArgumentNullException">The saved game is null.</exception>
        public static bool IsValid(GameCheckpointRecord checkpointRecord)
        {
            if (checkpointRecord == null)
            {
                throw new ArgumentNullException(nameof(checkpointRecord), LogMessages.NullCheckpointRecordMessage);
            }

            Func<CheckpointPlayerRecord, bool> isPlayerValid = IsPlayerValid;
            bool isSpeedValid = string.IsNullOrEmpty(checkpointRecord.Speed)
                || Enum.IsDefined(typeof(GameSpeed), checkpointRecord.Speed);
            bool canStart = isSpeedValid && checkpointRecord.Players.Count >= MinimumPlayers;
            bool isTurnValid = IsTurnValid(checkpointRecord);
            bool arePlayersValid = checkpointRecord.Players.All(isPlayerValid);

            return canStart && isTurnValid && arePlayersValid;
        }

        private static bool IsTurnValid(GameCheckpointRecord checkpointRecord)
        {
            bool areRollsInRange = checkpointRecord.RollsMade >= NoRolls
                && checkpointRecord.RollsMade <= YachtGame.RollsPerTurn;
            bool hasRolled = checkpointRecord.RollsMade > NoRolls;
            bool areDiceValid = !hasRolled || AreDiceValid(checkpointRecord.Dice);

            return areRollsInRange && areDiceValid;
        }

        private static bool AreDiceValid(List<RolledDieRecord> dice)
        {
            Func<RolledDieRecord, bool> isFace =
                die => die.Value >= DiceHand.MinimumFaceValue && die.Value <= DiceHand.MaximumFaceValue;

            return dice.Count == DiceHand.DiceCount && dice.All(isFace);
        }

        private static bool IsPlayerValid(CheckpointPlayerRecord player)
        {
            int categoryCount = ScoreCalculator.All.Count;
            Func<ScoreRecord, bool> arePointsInRange =
                score => score.Points >= NoPoints && score.Points <= ScoreCalculator.MaximumCategoryPoints;
            bool hasName = !string.IsNullOrWhiteSpace(player.PlayerName);
            bool isBonusInRange = player.YachtBonusCount >= NoBonuses && player.YachtBonusCount <= categoryCount;
            bool areScoresValid = player.Scores.Count <= categoryCount && player.Scores.All(arePointsInRange);

            return hasName && isBonusInRange && areScoresValid;
        }
    }
}
