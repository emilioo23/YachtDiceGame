using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Decides which achievements a player has unlocked from the statistics of the player. The result is always
    /// calculated, so it is never saved.
    /// </summary>
    public static class AchievementRules
    {
        private const int NoMeasuredValue = 0;

        /// <summary>
        /// Gets the identifiers of the achievements that the statistics of a player unlock.
        /// </summary>
        /// <param name="achievements">Achievements of the game.</param>
        /// <param name="statistics">Statistics of the player.</param>
        /// <returns>The identifiers of the unlocked achievements, in the order of the list.</returns>
        /// <exception cref="ArgumentNullException">The achievements or the statistics are null.</exception>
        public static List<int> GetUnlockedIds(
            IEnumerable<AchievementRule> achievements,
            PlayerStatistics statistics)
        {
            if (achievements == null)
            {
                throw new ArgumentNullException(nameof(achievements), LogMessages.NullRulesMessage);
            }

            if (statistics == null)
            {
                throw new ArgumentNullException(nameof(statistics), LogMessages.NullStatisticsMessage);
            }

            Func<AchievementRule, bool> isUnlocked = rule => IsUnlocked(rule, statistics);

            return achievements.Where(isUnlocked).Select(rule => rule.Id).ToList();
        }

        private static bool IsUnlocked(AchievementRule rule, PlayerStatistics statistics)
        {
            bool hasPlayedEnough = statistics.GamesPlayed >= rule.MinimumGames;

            return hasPlayedEnough && Measure(rule.Metric, statistics) >= rule.RequiredValue;
        }

        private static int Measure(AchievementMetric metric, PlayerStatistics statistics)
        {
            int measuredValue;

            switch (metric)
            {
                case AchievementMetric.GamesPlayed:
                    measuredValue = statistics.GamesPlayed;
                    break;
                case AchievementMetric.Wins:
                    measuredValue = statistics.Wins;
                    break;
                case AchievementMetric.BestScore:
                    measuredValue = statistics.BestScore;
                    break;
                case AchievementMetric.WinRatePercentage:
                    measuredValue = statistics.WinRatePercentage;
                    break;
                case AchievementMetric.Level:
                    measuredValue = statistics.Level;
                    break;
                case AchievementMetric.Experience:
                    measuredValue = statistics.Experience;
                    break;
                case AchievementMetric.GamesAgainstComputer:
                    measuredValue = statistics.GamesAgainstComputer;
                    break;
                case AchievementMetric.WinsAgainstComputer:
                    measuredValue = statistics.WinsAgainstComputer;
                    break;
                default:
                    measuredValue = NoMeasuredValue;
                    break;
            }

            return measuredValue;
        }
    }
}
