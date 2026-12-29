using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Players
{
    /// <summary>
    /// Order, positions and size of the leaderboard.
    /// </summary>
    public class LeaderboardServiceTests
    {
        private const string PlayerName = "emilio";
        private const string FirstOpponentName = "gabriel";
        private const string SecondOpponentName = "DanielPL";
        private const int RankingPoints = 500;
        private const int LowerRankingPoints = 120;
        private const int ManyWins = 4;
        private const int FewWins = 1;
        private const int FirstPlace = 1;
        private const int ThirdPlace = 3;
        private const int TopSize = 100;
        private const int TwoEntries = 2;
        private const int RankingGames = 9;
        private const int RankingLevel = 4;
        private const int RankingExperience = 350;
        private const int NoExperience = 0;
        private const int NegativeExperience = -1;
        private const int FirstLevel = 1;
        private const int SecondLevelExperience = 100;
        private const int ThirdLevelExperience = 200;
        private const int FourthLevelExperience = 300;
        private const string RankedPlayerNameFormat = "jugador_{0}";

        private readonly InMemoryRankingRepository _ranking = new InMemoryRankingRepository();
        private readonly LeaderboardService _service;

        /// <summary>
        /// Prepares the service with an empty ranking.
        /// </summary>
        public LeaderboardServiceTests()
        {
            _service = new LeaderboardService(_ranking, CreateLevelTable());
        }

        [Fact]
        public void Constructor_NullRankingRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new LeaderboardService(null, CreateLevelTable()));
        }

        [Fact]
        public void Constructor_NullLevelTable_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new LeaderboardService(_ranking, null));
        }

        [Fact]
        public void GetTopPlayers_SamePointsDifferentWins_PutsTheOneWithMoreWinsFirst()
        {
            AddRanking(FirstOpponentName, RankingPoints, FewWins);
            AddRanking(SecondOpponentName, RankingPoints, ManyWins);
            var namesExpected = new List<string> { SecondOpponentName, FirstOpponentName };

            List<LeaderboardEntry> entries = _service.GetTopPlayers(PlayerName);

            List<string> namesResult = entries.Select(leaderboardEntry => leaderboardEntry.DisplayName).ToList();

            Assert.Equal(namesExpected, namesResult);
        }

        [Fact]
        public void GetTopPlayers_SamePointsAndWins_SharesThePosition()
        {
            AddRanking(PlayerName, RankingPoints, ManyWins);
            AddRanking(FirstOpponentName, RankingPoints, ManyWins);
            AddRanking(SecondOpponentName, LowerRankingPoints, ManyWins);
            var positionsExpected = new List<int> { FirstPlace, FirstPlace, ThirdPlace };

            List<LeaderboardEntry> entries = _service.GetTopPlayers(PlayerName);

            List<int> positionsResult = entries.Select(leaderboardEntry => leaderboardEntry.Position).ToList();

            Assert.Equal(positionsExpected, positionsResult);
        }

        [Fact]
        public void GetTopPlayers_ViewerOutsideTheTop_AddsTheViewerAtTheEnd()
        {
            AddPlayersAbove(TopSize);
            AddRanking(PlayerName, LowerRankingPoints, FewWins);
            var lastEntryExpected = new { DisplayName = PlayerName, Position = TopSize + 1 };

            List<LeaderboardEntry> entries = _service.GetTopPlayers(PlayerName);

            LeaderboardEntry lastEntryResult = entries.Last();

            Assert.Equivalent(lastEntryExpected, lastEntryResult);
        }

        [Fact]
        public void GetTopPlayers_ViewerInsideTheTop_DoesNotRepeatTheViewer()
        {
            AddRanking(PlayerName, RankingPoints, ManyWins);
            AddRanking(FirstOpponentName, LowerRankingPoints, FewWins);

            List<LeaderboardEntry> entries = _service.GetTopPlayers(PlayerName);

            Assert.Equal(TwoEntries, entries.Count);
        }

        [Fact]
        public void GetTopPlayers_MoreThanTheTop_ShowsOnlyTheTop()
        {
            AddPlayersAbove(TopSize + 1);

            List<LeaderboardEntry> entries = _service.GetTopPlayers(PlayerName);

            Assert.Equal(TopSize, entries.Count);
        }

        [Fact]
        public void GetTopPlayers_AnyPlayer_CalculatesTheLevelAndKeepsTheGamesPlayed()
        {
            _ranking.AddRankingRecord(new PlayerRankingRecord
            {
                DisplayName = PlayerName,
                TotalPoints = RankingPoints,
                Wins = ManyWins,
                GamesPlayed = RankingGames,
                Experience = RankingExperience
            });
            var leaderboardEntryExpected = new { GamesPlayed = RankingGames, Level = RankingLevel };

            LeaderboardEntry leaderboardEntryResult = _service.GetTopPlayers(PlayerName).Single();

            Assert.Equivalent(leaderboardEntryExpected, leaderboardEntryResult);
        }

        [Fact]
        public void GetTopPlayers_NegativeExperience_ShowsTheFirstLevel()
        {
            _ranking.AddRankingRecord(new PlayerRankingRecord
            {
                DisplayName = PlayerName,
                Experience = NegativeExperience
            });

            LeaderboardEntry leaderboardEntryResult = _service.GetTopPlayers(PlayerName).Single();

            Assert.Equal(FirstLevel, leaderboardEntryResult.Level);
        }

        private void AddRanking(string name, int totalPoints, int wins)
        {
            var record = new PlayerRankingRecord { DisplayName = name, TotalPoints = totalPoints, Wins = wins };

            _ranking.AddRankingRecord(record);
        }

        private void AddPlayersAbove(int count)
        {
            for (int number = 0; number < count; number++)
            {
                string name = string.Format(CultureInfo.InvariantCulture, RankedPlayerNameFormat, number);

                AddRanking(name, RankingPoints + number, ManyWins);
            }
        }

        private static LevelTable CreateLevelTable()
        {
            return new LevelTable(new[]
            {
                NoExperience,
                SecondLevelExperience,
                ThirdLevelExperience,
                FourthLevelExperience
            });
        }
    }
}
