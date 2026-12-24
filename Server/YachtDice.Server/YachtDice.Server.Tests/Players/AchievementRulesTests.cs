using System;
using System.Collections.Generic;
using Xunit;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Tests.Configuration;

namespace YachtDice.Server.Tests.Players
{
    /// <summary>
    /// Conditions that unlock the achievements of the players.
    /// </summary>
    public class AchievementRulesTests
    {
        private const int NoValue = 0;
        private const int FirstGameAchievementId = 1;
        private const int FirstWinAchievementId = 2;
        private const int ThirdWinAchievementId = 3;
        private const int FifthWinAchievementId = 4;
        private const int TenthGameAchievementId = 8;
        private const int WellStartedAchievementId = 12;
        private const int FastShooterAchievementId = 13;
        private const int AlmostPerfectAchievementId = 14;
        private const int YachtMasterAchievementId = 15;
        private const int DominantAchievementId = 16;
        private const int ApprenticeAchievementId = 18;
        private const int ExperiencedAchievementId = 19;
        private const int EliteAchievementId = 20;
        private const int GrandMasterAchievementId = 21;
        private const int CollectorAchievementId = 22;
        private const int MountainAchievementId = 23;
        private const int AgainstTheMachineAchievementId = 24;
        private const int BeatTheMachineAchievementId = 25;
        private const int RobotTerrorAchievementId = 26;
        private const int FourWins = 4;
        private const int TenWins = 10;
        private const int OneGame = 1;
        private const int FiveGames = 5;
        private const int TenGames = 10;
        private const int OneWin = 1;
        private const int FiveWins = 5;
        private const int SixWins = 6;
        private const int PerfectWinRate = 100;
        private const int DominantWinRate = 60;
        private const int HighestScore = 300;
        private const int TopLevel = 20;
        private const int MountainExperience = 5000;

        private readonly IReadOnlyList<AchievementRule> _achievements = GameRulesFile.Load().Achievements.Rules;

        [Fact]
        public void GetUnlockedIds_PlayerWithoutGames_ReturnsNoAchievements()
        {
            List<int> unlockedIds = AchievementRules.GetUnlockedIds(_achievements, new PlayerStatistics());

            Assert.Empty(unlockedIds);
        }

        [Fact]
        public void GetUnlockedIds_OneGameAndOneWin_UnlocksTheFirstGameAndTheFirstWin()
        {
            var statistics = new PlayerStatistics { GamesPlayed = OneGame, Wins = OneWin };
            var idsExpected = new List<int> { FirstGameAchievementId, FirstWinAchievementId };

            List<int> unlockedIdsResult = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Equal(idsExpected, unlockedIdsResult);
        }

        [Fact]
        public void GetUnlockedIds_BestScoreOfThreeHundred_UnlocksTheFourScoreAchievements()
        {
            var statistics = new PlayerStatistics { GamesPlayed = OneGame, BestScore = HighestScore };
            var idsExpected = new List<int>
            {
                FirstGameAchievementId,
                WellStartedAchievementId,
                FastShooterAchievementId,
                AlmostPerfectAchievementId,
                YachtMasterAchievementId
            };

            List<int> unlockedIdsResult = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Equal(idsExpected, unlockedIdsResult);
        }

        [Fact]
        public void GetUnlockedIds_PerfectWinRateWithFewGames_DoesNotUnlockTheWinRateAchievements()
        {
            var statistics = new PlayerStatistics
            {
                GamesPlayed = FiveGames,
                Wins = FiveWins,
                WinRatePercentage = PerfectWinRate
            };
            var idsExpected = new List<int>
            {
                FirstGameAchievementId,
                FirstWinAchievementId,
                ThirdWinAchievementId,
                FifthWinAchievementId
            };

            List<int> unlockedIdsResult = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Equal(idsExpected, unlockedIdsResult);
        }

        [Fact]
        public void GetUnlockedIds_SixtyPercentOfTenGames_UnlocksTheDominantAchievement()
        {
            var statistics = new PlayerStatistics
            {
                GamesPlayed = TenGames,
                Wins = SixWins,
                WinRatePercentage = DominantWinRate
            };
            var idsExpected = new List<int>
            {
                FirstGameAchievementId,
                FirstWinAchievementId,
                ThirdWinAchievementId,
                FifthWinAchievementId,
                TenthGameAchievementId,
                DominantAchievementId
            };

            List<int> unlockedIdsResult = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Equal(idsExpected, unlockedIdsResult);
        }

        [Fact]
        public void GetUnlockedIds_TopLevel_UnlocksTheFourLevelAchievements()
        {
            var statistics = new PlayerStatistics { Level = TopLevel };
            var idsExpected = new List<int>
            {
                ApprenticeAchievementId,
                ExperiencedAchievementId,
                EliteAchievementId,
                GrandMasterAchievementId
            };

            List<int> unlockedIdsResult = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Equal(idsExpected, unlockedIdsResult);
        }

        [Fact]
        public void GetUnlockedIds_FiveThousandExperience_UnlocksTheTwoExperienceAchievements()
        {
            var statistics = new PlayerStatistics { Experience = MountainExperience };
            var idsExpected = new List<int> { CollectorAchievementId, MountainAchievementId };

            List<int> unlockedIdsResult = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Equal(idsExpected, unlockedIdsResult);
        }

        [Fact]
        public void GetUnlockedIds_NoValueForTheMetric_ReturnsNoAchievements()
        {
            var achievements = new[]
            {
                new AchievementRule(FirstGameAchievementId, AchievementMetric.GamesPlayed, OneGame)
            };

            List<int> unlockedIds = AchievementRules.GetUnlockedIds(
                achievements,
                new PlayerStatistics { GamesPlayed = NoValue });

            Assert.Empty(unlockedIds);
        }

        [Fact]
        public void GetUnlockedIds_OneGameAgainstTheComputer_UnlocksAgainstTheMachine()
        {
            var statistics = new PlayerStatistics { GamesPlayed = OneGame, GamesAgainstComputer = OneGame };

            List<int> unlockedIds = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Contains(AgainstTheMachineAchievementId, unlockedIds);
        }

        [Fact]
        public void GetUnlockedIds_GamesOnlyAgainstPeople_DoesNotUnlockAgainstTheMachine()
        {
            var statistics = new PlayerStatistics { GamesPlayed = TenGames };

            List<int> unlockedIds = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.DoesNotContain(AgainstTheMachineAchievementId, unlockedIds);
        }

        [Fact]
        public void GetUnlockedIds_FourWinsAgainstTheComputer_DoesNotUnlockBeatTheMachine()
        {
            var statistics = new PlayerStatistics { GamesAgainstComputer = FourWins, WinsAgainstComputer = FourWins };

            List<int> unlockedIds = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.DoesNotContain(BeatTheMachineAchievementId, unlockedIds);
        }

        [Fact]
        public void GetUnlockedIds_FiveWinsAgainstTheComputer_UnlocksBeatTheMachine()
        {
            var statistics = new PlayerStatistics { GamesAgainstComputer = FiveWins, WinsAgainstComputer = FiveWins };

            List<int> unlockedIds = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Contains(BeatTheMachineAchievementId, unlockedIds);
        }

        [Fact]
        public void GetUnlockedIds_TenWinsAgainstTheComputer_UnlocksRobotTerror()
        {
            var statistics = new PlayerStatistics { GamesAgainstComputer = TenWins, WinsAgainstComputer = TenWins };

            List<int> unlockedIds = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.Contains(RobotTerrorAchievementId, unlockedIds);
        }

        [Fact]
        public void GetUnlockedIds_TenWinsOnlyAgainstPeople_DoesNotUnlockRobotTerror()
        {
            var statistics = new PlayerStatistics { GamesPlayed = TenGames, Wins = TenWins };

            List<int> unlockedIds = AchievementRules.GetUnlockedIds(_achievements, statistics);

            Assert.DoesNotContain(RobotTerrorAchievementId, unlockedIds);
        }

        [Fact]
        public void GetUnlockedIds_NullAchievements_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => AchievementRules.GetUnlockedIds(null, new PlayerStatistics()));
        }

        [Fact]
        public void GetUnlockedIds_NullStatistics_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => AchievementRules.GetUnlockedIds(_achievements, null));
        }
    }
}
