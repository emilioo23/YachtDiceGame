using System;
using System.Collections.Generic;
using Xunit;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Tests.Configuration;

namespace YachtDice.Server.Tests.Players
{
    /// <summary>
    /// List of the achievements of the game and the titles that they give.
    /// </summary>
    public class AchievementCatalogTests
    {
        private const int FirstGameAchievementId = 1;
        private const int FirstWinAchievementId = 2;
        private const int CollectorAchievementId = 22;
        private const int AchievementCount = 26;
        private const int BeatTheMachineAchievementId = 25;
        private const int RobotTerrorAchievementId = 26;
        private const int UnknownTitleId = 99;
        private const int OneGame = 1;
        private const int OneWin = 1;

        private readonly AchievementCatalog _catalog = GameRulesFile.Load().Achievements;

        [Fact]
        public void GetAll_Always_ReturnsEveryAchievement()
        {
            Assert.Equal(AchievementCount, _catalog.Rules.Count);
        }

        [Fact]
        public void IsTitleAvailable_DefaultTitle_ReturnsTrueWithoutAchievements()
        {
            bool isAvailable = _catalog.IsTitleAvailable(AchievementCatalog.DefaultTitleId, new List<int>());

            Assert.True(isAvailable);
        }

        [Fact]
        public void IsTitleAvailable_UnlockedTitle_ReturnsTrue()
        {
            var unlockedIds = new List<int> { FirstWinAchievementId };

            bool isAvailable = _catalog.IsTitleAvailable(FirstWinAchievementId, unlockedIds);

            Assert.True(isAvailable);
        }

        [Fact]
        public void IsTitleAvailable_LockedTitle_ReturnsFalse()
        {
            bool isAvailable = _catalog.IsTitleAvailable(FirstWinAchievementId, new List<int>());

            Assert.False(isAvailable);
        }

        [Fact]
        public void IsTitleAvailable_UnknownTitleEvenIfListed_ReturnsFalse()
        {
            var unlockedIds = new List<int> { UnknownTitleId };

            bool isAvailable = _catalog.IsTitleAvailable(UnknownTitleId, unlockedIds);

            Assert.False(isAvailable);
        }

        [Fact]
        public void ExistsTitle_AchievementWithoutTitle_ReturnsFalse()
        {
            Assert.False(_catalog.ExistsTitle(CollectorAchievementId));
        }

        [Fact]
        public void ExistsTitle_UnknownId_ReturnsFalse()
        {
            Assert.False(_catalog.ExistsTitle(UnknownTitleId));
        }

        [Fact]
        public void ExistsTitle_DefaultTitle_ReturnsTrue()
        {
            Assert.True(_catalog.ExistsTitle(AchievementCatalog.DefaultTitleId));
        }

        [Fact]
        public void Constructor_RepeatedIdentifier_ThrowsArgumentException()
        {
            var rules = new[]
            {
                new AchievementRule(FirstGameAchievementId, AchievementMetric.GamesPlayed, OneGame),
                new AchievementRule(FirstGameAchievementId, AchievementMetric.Wins, OneWin)
            };

            Assert.Throws<ArgumentException>(() => new AchievementCatalog(rules));
        }

        [Fact]
        public void Constructor_IdentifierOfTheDefaultTitle_ThrowsArgumentException()
        {
            var rules = new[]
            {
                new AchievementRule(AchievementCatalog.DefaultTitleId, AchievementMetric.GamesPlayed, OneGame)
            };

            Assert.Throws<ArgumentException>(() => new AchievementCatalog(rules));
        }

        [Fact]
        public void ExistsTitle_RobotTerror_ReturnsTrue()
        {
            bool exists = _catalog.ExistsTitle(RobotTerrorAchievementId);

            Assert.True(exists);
        }

        [Fact]
        public void ExistsTitle_BeatTheMachine_ReturnsFalse()
        {
            bool exists = _catalog.ExistsTitle(BeatTheMachineAchievementId);

            Assert.False(exists);
        }

        [Fact]
        public void Constructor_NullRules_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new AchievementCatalog(null));
        }

        [Fact]
        public void Constructor_NewRule_UnlocksATitle()
        {
            var rule = new AchievementRule(FirstWinAchievementId, AchievementMetric.Wins, OneGame);

            Assert.True(rule.HasTitle);
        }
    }
}
