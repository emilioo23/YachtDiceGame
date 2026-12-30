using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Configuration
{
    /// <summary>
    /// Rules of the game and the reader of their file.
    /// </summary>
    public sealed class GameRules
    {
        private const string GameModesElement = "gameModes";
        private const string ModeElement = "mode";
        private const string SpeedAttribute = "speed";
        private const string TurnSecondsAttribute = "turnSeconds";
        private const string LevelsElement = "levels";
        private const string LevelElement = "level";
        private const string ExperienceAttribute = "experience";
        private const string AchievementsElement = "achievements";
        private const string AchievementElement = "achievement";
        private const string IdAttribute = "id";
        private const string MetricAttribute = "metric";
        private const string RequiredValueAttribute = "requiredValue";
        private const string MinimumGamesAttribute = "minimumGames";
        private const string HasTitleAttribute = "hasTitle";

        /// <summary>
        /// Initializes the rules of the game.
        /// </summary>
        /// <param name="turnDuration">Seconds that a turn lasts in each game mode.</param>
        /// <param name="levelTable">Experience that each level needs.</param>
        /// <param name="achievements">Achievements that the players can unlock.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public GameRules(TurnDuration turnDuration, LevelTable levelTable, AchievementCatalog achievements)
        {
            TurnDuration = turnDuration ?? throw new ArgumentNullException(nameof(turnDuration),
                LogMessages.NullRuleMessage);
            LevelTable = levelTable ?? throw new ArgumentNullException(nameof(levelTable), LogMessages.NullRuleMessage);
            Achievements = achievements ?? throw new ArgumentNullException(nameof(achievements),
                LogMessages.NullRuleMessage);
        }

        /// <summary>
        /// Gets the seconds that a turn lasts in each game mode.
        /// </summary>
        public TurnDuration TurnDuration { get; }

        /// <summary>
        /// Gets the experience that each level needs.
        /// </summary>
        public LevelTable LevelTable { get; }

        /// <summary>
        /// Gets the achievements that the players can unlock.
        /// </summary>
        public AchievementCatalog Achievements { get; }

        /// <summary>
        /// Reads the game modes, the levels and the achievements of the document.
        /// </summary>
        /// <param name="document">XML document with the rules of the game.</param>
        /// <returns>The rules of the game.</returns>
        /// <exception cref="ArgumentNullException">The document is null.</exception>
        /// <exception cref="InvalidOperationException">A section is missing or a value is not valid.</exception>
        /// <exception cref="ArgumentException">The levels, the modes or the achievements break their rules.</exception>
        public static GameRules Read(XDocument document)
        {
            XElement root = document?.Root ?? throw new ArgumentNullException(nameof(document),
                LogMessages.NullDocumentMessage);

            return new GameRules(
                ReadTurnDuration(GetSection(root, GameModesElement)),
                ReadLevelTable(GetSection(root, LevelsElement)),
                ReadAchievements(GetSection(root, AchievementsElement)));
        }

        private static XElement GetSection(XElement root, string sectionName)
        {
            XElement section = root.Element(sectionName);

            if (section == null)
            {
                string message = string.Format(CultureInfo.InvariantCulture, LogMessages.MissingSectionFormat,
                    sectionName);

                throw new InvalidOperationException(message);
            }

            return section;
        }

        private static TurnDuration ReadTurnDuration(XElement gameModes)
        {
            var secondsBySpeed = new Dictionary<GameSpeed, int>();

            foreach (XElement gameMode in gameModes.Elements(ModeElement))
            {
                GameSpeed speed = ReadEnum<GameSpeed>(gameMode, SpeedAttribute);

                secondsBySpeed[speed] = ReadNumber(gameMode, TurnSecondsAttribute);
            }

            return new TurnDuration(secondsBySpeed);
        }

        private static LevelTable ReadLevelTable(XElement levels)
        {
            List<int> thresholds = levels.Elements(LevelElement)
                .Select(level => ReadNumber(level, ExperienceAttribute))
                .ToList();

            return new LevelTable(thresholds);
        }

        private static AchievementCatalog ReadAchievements(XElement achievements)
        {
            List<AchievementRule> rules = achievements.Elements(AchievementElement)
                .Select(ReadAchievement)
                .ToList();

            return new AchievementCatalog(rules);
        }

        private static AchievementRule ReadAchievement(XElement achievement)
        {
            var rule = new AchievementRule(
                ReadNumber(achievement, IdAttribute),
                ReadEnum<AchievementMetric>(achievement, MetricAttribute),
                ReadNumber(achievement, RequiredValueAttribute));

            bool hasMinimumGames = achievement.Attribute(MinimumGamesAttribute) != null;

            if (hasMinimumGames)
            {
                rule.MinimumGames = ReadNumber(achievement, MinimumGamesAttribute);
            }

            rule.HasTitle = ReadHasTitle(achievement);

            return rule;
        }

        private static bool ReadHasTitle(XElement achievement)
        {
            string attributeText = (string)achievement.Attribute(HasTitleAttribute);
            var hasTitle = true;
            bool isValid = attributeText == null || bool.TryParse(attributeText, out hasTitle);

            if (!isValid)
            {
                string problemMessage = FormatProblem(LogMessages.InvalidValueFormat, achievement, HasTitleAttribute);

                throw new InvalidOperationException(problemMessage);
            }

            return hasTitle;
        }

        private static int ReadNumber(XElement element, string attributeName)
        {
            string attributeText = (string)element.Attribute(attributeName);
            bool isNumber = int.TryParse(
                attributeText,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int attributeNumber);

            if (!isNumber)
            {
                string problemMessage = FormatProblem(LogMessages.GameInvalidNumberFormat, element, attributeName);

                throw new InvalidOperationException(problemMessage);
            }

            return attributeNumber;
        }

        private static TEnum ReadEnum<TEnum>(XElement element, string attributeName)
            where TEnum : struct
        {
            string attributeText = (string)element.Attribute(attributeName);
            bool isName = Enum.TryParse(attributeText, false, out TEnum attributeValue);
            bool isDefinedName = isName && Enum.IsDefined(typeof(TEnum), attributeText);

            if (!isDefinedName)
            {
                string problemMessage = FormatProblem(LogMessages.InvalidValueFormat, element, attributeName);

                throw new InvalidOperationException(problemMessage);
            }

            return attributeValue;
        }

        private static string FormatProblem(string format, XElement element, string attributeName)
        {
            return string.Format(CultureInfo.InvariantCulture, format, attributeName, element.Name.LocalName);
        }
    }
}
