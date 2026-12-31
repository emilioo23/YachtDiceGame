using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Experience that each level needs and the experience that a player gains in a game.
    /// </summary>
    public sealed class LevelTable
    {
        /// <summary>
        /// Base experience of a player who wins the game.
        /// </summary>
        public const int WinnerBaseExperience = 100;

        /// <summary>
        /// Base experience of a player who completes the game without winning it.
        /// </summary>
        public const int LoserBaseExperience = 30;

        private const int StartingExperience = 0;
        private const int FirstLevel = 1;
        private const int NoPoints = 0;

        private readonly List<int> _thresholds;

        /// <summary>
        /// Initializes the table with the experience that each level needs, from the first level to the last.
        /// </summary>
        /// <param name="thresholds">Experience needed to reach each level.</param>
        /// <exception cref="ArgumentNullException">The thresholds are null.</exception>
        /// <exception cref="ArgumentException">The thresholds are empty, do not start at zero or are not
        /// ascending.</exception>
        public LevelTable(IEnumerable<int> thresholds)
        {
            if (thresholds == null)
            {
                throw new ArgumentNullException(nameof(thresholds), LogMessages.NullThresholdsMessage);
            }

            List<int> levelThresholds = thresholds.ToList();

            if (levelThresholds.Count == 0)
            {
                throw new ArgumentException(LogMessages.EmptyThresholdsMessage, nameof(thresholds));
            }

            if (levelThresholds.First() != StartingExperience)
            {
                throw new ArgumentException(LogMessages.InvalidFirstThresholdMessage, nameof(thresholds));
            }

            if (!IsAscending(levelThresholds))
            {
                throw new ArgumentException(LogMessages.UnorderedThresholdsMessage, nameof(thresholds));
            }

            _thresholds = levelThresholds;
        }

        /// <summary>
        /// Gets the highest level that the table has.
        /// </summary>
        public int MaxLevel => _thresholds.Count;

        /// <summary>
        /// Gets the level that a player has with the given experience.
        /// </summary>
        /// <param name="experience">Accumulated experience of the player.</param>
        /// <returns>The level of the player, starting at one.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The experience is negative.</exception>
        public int GetLevel(int experience)
        {
            if (experience < StartingExperience)
            {
                throw new ArgumentOutOfRangeException(nameof(experience), LogMessages.NegativeExperienceMessage);
            }

            Func<int, bool> isReached = threshold => threshold <= experience;

            return _thresholds.Count(isReached);
        }

        /// <summary>
        /// Gets the experience that a level needs. A level above the last one counts as the last one.
        /// </summary>
        /// <param name="level">Level of the player, starting at one.</param>
        /// <returns>The experience where the level starts.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The level is lower than one.</exception>
        public int GetLevelStart(int level)
        {
            if (level < FirstLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), LogMessages.InvalidLevelMessage);
            }

            int levelIndex = Math.Min(level, MaxLevel) - 1;

            return _thresholds[levelIndex];
        }

        /// <summary>
        /// Gets the experience that the level after the given one needs. At the last level there is no next
        /// level, so it returns the experience of the last level.
        /// </summary>
        /// <param name="level">Level of the player, starting at one.</param>
        /// <returns>The experience where the next level starts.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The level is lower than one.</exception>
        public int GetNextLevelStart(int level)
        {
            if (level < FirstLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), LogMessages.InvalidLevelMessage);
            }

            return GetLevelStart(Math.Min(level + 1, MaxLevel));
        }

        /// <summary>
        /// Calculates the experience that a player earns for completing a game.
        /// </summary>
        /// <param name="scorecardTotal">Total of the scorecard of the player when the game finished.</param>
        /// <param name="isWinner">True if the player won the game.</param>
        /// <returns>The experience earned in the game.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The total is negative.</exception>
        public static int CalculateGain(int scorecardTotal, bool isWinner)
        {
            if (scorecardTotal < NoPoints)
            {
                throw new ArgumentOutOfRangeException(nameof(scorecardTotal), LogMessages.NegativeTotalMessage);
            }

            int baseExperience = isWinner ? WinnerBaseExperience : LoserBaseExperience;

            return baseExperience + scorecardTotal;
        }

        /// <summary>
        /// Gets the experience that counts for a player from the one saved in the database, where someone could
        /// change it by hand.
        /// </summary>
        /// <param name="savedExperience">Experience saved in the account, or null if it has none.</param>
        /// <returns>The saved experience, or zero if it is missing or negative.</returns>
        public static int CorrectExperience(int? savedExperience)
        {
            return Math.Max(savedExperience ?? StartingExperience, StartingExperience);
        }

        /// <summary>
        /// Adds the experience earned in a game to the one that the player had. The total stops at the largest
        /// value that can be saved, so it never becomes negative.
        /// </summary>
        /// <param name="experience">Experience of the player before the game.</param>
        /// <param name="gain">Experience earned in the game.</param>
        /// <returns>The experience of the player after the game.</returns>
        public static int AddGain(int experience, int gain)
        {
            long totalExperience = (long)experience + gain;

            return (int)Math.Min(totalExperience, int.MaxValue);
        }

        private static bool IsAscending(List<int> thresholds)
        {
            var isAscending = true;

            for (int levelIndex = 1; levelIndex < thresholds.Count; levelIndex++)
            {
                isAscending = isAscending && thresholds[levelIndex] > thresholds[levelIndex - 1];
            }

            return isAscending;
        }
    }
}
