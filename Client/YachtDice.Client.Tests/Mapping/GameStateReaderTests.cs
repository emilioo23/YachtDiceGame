using System.Collections.Generic;
using Xunit;
using YachtDice.GameServiceReference;
using YachtDice.Mapping;

namespace YachtDice.Client.Tests.Mapping
{
    /// <summary>
    /// What a state of the game says about one of its players.
    /// </summary>
    public class GameStateReaderTests
    {
        private const string PlayerId = "gabriel-id";
        private const string OpponentId = "emilio-id";
        private const string UnknownId = "unknown-id";
        private const string PlayerName = "gabrielhernandez";
        private const int YachtPoints = 50;
        private const int YachtBonus = 100;

        [Fact]
        public void FindPlayerName_KnownPlayer_ReturnsTheName()
        {
            string nameResult = GameStateReader.FindPlayerName(CreateState(), PlayerId);

            Assert.Equal(PlayerName, nameResult);
        }

        [Fact]
        public void FindPlayerName_UnknownPlayer_ReturnsAnEmptyText()
        {
            string nameResult = GameStateReader.FindPlayerName(CreateState(), UnknownId);

            Assert.Empty(nameResult);
        }

        [Fact]
        public void FindAbsentPlayers_OneAbsentPlayer_ReturnsOnlyThatPlayer()
        {
            string[] absentExpected = { OpponentId };

            IEnumerable<string> absentResult = GameStateReader.FindAbsentPlayers(CreateState()).Keys;

            Assert.Equal(absentExpected, absentResult);
        }

        [Fact]
        public void FindYachtScore_KnownPlayer_ReturnsTheYachtBox()
        {
            CategoryScore scoreResult = GameStateReader.FindYachtScore(CreateState(), PlayerId);

            Assert.Equal(YachtPoints, scoreResult.Points);
        }

        [Fact]
        public void FindYachtScore_UnknownPlayer_ReturnsNull()
        {
            CategoryScore scoreResult = GameStateReader.FindYachtScore(CreateState(), UnknownId);

            Assert.Null(scoreResult);
        }

        [Fact]
        public void HasNewYachtBonus_BonusGrew_ReturnsTrue()
        {
            GameState state = CreateState();
            state.Players[0].YachtBonus = YachtBonus;

            bool hasBonusResult = GameStateReader.HasNewYachtBonus(CreateState(), state);

            Assert.True(hasBonusResult);
        }

        [Fact]
        public void HasNewYachtBonus_SameBonus_ReturnsFalse()
        {
            bool hasBonusResult = GameStateReader.HasNewYachtBonus(CreateState(), CreateState());

            Assert.False(hasBonusResult);
        }

        [Fact]
        public void HasNewYachtBonus_PlayerNoLongerInTheGame_ReturnsFalse()
        {
            GameState state = CreateState();
            state.Players = new PlayerScorecard[] { };

            bool hasBonusResult = GameStateReader.HasNewYachtBonus(CreateState(), state);

            Assert.False(hasBonusResult);
        }

        private static GameState CreateState()
        {
            var player = new PlayerScorecard
            {
                PlayerId = PlayerId,
                Name = PlayerName,
                IsPresent = true,
                Scores = new[]
                {
                    new CategoryScore { Category = ScoreCategory.Ones },
                    new CategoryScore { Category = ScoreCategory.Yacht, Points = YachtPoints }
                }
            };
            var opponent = new PlayerScorecard { PlayerId = OpponentId, Scores = new CategoryScore[] { } };

            return new GameState { CurrentPlayerId = PlayerId, Players = new[] { player, opponent } };
        }
    }
}
