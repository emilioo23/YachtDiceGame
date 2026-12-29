using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// List of the achievements of the game, read from the configuration of the server, and their titles.
    /// <see cref="AchievementRules"/> decides which ones a player has unlocked.
    /// </summary>
    public sealed class AchievementCatalog
    {
        /// <summary>
        /// Identifier of the title that every player has from the start.
        /// </summary>
        public const int DefaultTitleId = 0;

        private readonly IReadOnlyList<AchievementRule> _rules;

        /// <summary>
        /// Initializes the catalog with the rules of the achievements, in the order in which they are shown.
        /// </summary>
        /// <param name="rules">Rules of the achievements.</param>
        /// <exception cref="ArgumentNullException">The rules are null.</exception>
        /// <exception cref="ArgumentException">Two rules share an identifier or one uses the default title.</exception>
        public AchievementCatalog(IEnumerable<AchievementRule> rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules), LogMessages.NullRulesMessage);
            }

            List<AchievementRule> ruleList = rules.ToList();
            bool hasRepeatedId = ruleList.Select(rule => rule.Id).Distinct().Count() != ruleList.Count;
            bool usesDefaultTitle = ruleList.Any(IsDefaultTitleRule);

            if (hasRepeatedId)
            {
                throw new ArgumentException(LogMessages.RepeatedIdMessage, nameof(rules));
            }

            if (usesDefaultTitle)
            {
                throw new ArgumentException(LogMessages.DefaultTitleIdMessage, nameof(rules));
            }

            _rules = ruleList;
        }

        /// <summary>
        /// Gets the rules of all the achievements, in the order in which they are shown.
        /// </summary>
        public IReadOnlyList<AchievementRule> Rules => _rules;

        /// <summary>
        /// Decides if a player can use a title.
        /// </summary>
        /// <param name="titleId">Identifier of the title.</param>
        /// <param name="unlockedIds">Identifiers of the achievements that the player has unlocked.</param>
        /// <returns>True if the title is the default one or its achievement is unlocked.</returns>
        public bool IsTitleAvailable(int titleId, List<int> unlockedIds)
        {
            bool isDefaultTitle = titleId == DefaultTitleId;
            bool isUnlockedTitle = ExistsTitle(titleId) && unlockedIds.Contains(titleId);

            return isDefaultTitle || isUnlockedTitle;
        }

        /// <summary>
        /// Decides if a title exists.
        /// </summary>
        /// <param name="titleId">Identifier of the title.</param>
        /// <returns>True if it is the default title or the title of an achievement.</returns>
        public bool ExistsTitle(int titleId)
        {
            Func<AchievementRule, bool> hasThatTitle = rule => rule.Id == titleId && rule.HasTitle;

            return titleId == DefaultTitleId || _rules.Any(hasThatTitle);
        }

        private static bool IsDefaultTitleRule(AchievementRule rule)
        {
            return rule.Id == DefaultTitleId;
        }
    }
}
