using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Game;

namespace YachtDice.Server.Tests.Game
{
    /// <summary>
    /// Rules that a saved game must follow before the server restores it: rolls, dice, points and bonuses that the
    /// game can really have.
    /// </summary>
    public class SavedGameRulesTests
    {
        private const string HostName = "Emilio23";
        private const string FriendName = "gabrielhernandez";
        private const string RoomCode = "ROOM01";
        private const string OnesName = "Ones";
        private const int NoFace = 0;
        private const int TooHighFace = 7;
        private const int FarTooHighFace = 9;
        private const string NormalSpeed = "Normal";
        private const string NumericSpeed = "99";
        private const string UnknownSpeed = "Turbo";
        private const int NegativeFace = -1;
        private const int NoRolls = 0;
        private const int OneRollMade = 1;
        private const int NegativeRolls = -3;
        private const int TooManyRolls = 4;
        private const int FarTooManyRolls = 99;
        private const int ValidPoints = 3;
        private const int NegativePoints = -50;
        private const int TooManyPoints = 51;
        private const int FarTooManyPoints = 99999;
        private const int NegativeBonus = -4;
        private const int TooManyBonuses = 13;
        private const int TooManyScores = 13;
        private const int FirstIndex = 0;
        private const int FirstPosition = 1;

        private static readonly int[] _dice = { 1, 2, 3, 4, 5 };

        [Fact]
        public void IsValid_GameWithPossibleData_ReturnsTrue()
        {
            bool isValidResult = SavedGameRules.IsValid(CreateRecord());

            Assert.True(isValidResult);
        }

        [Fact]
        public void IsValid_NullRecord_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SavedGameRules.IsValid(null));
        }

        [Fact]
        public void IsValid_TurnWithoutRollsAndEmptyDice_ReturnsTrue()
        {
            GameCheckpointRecord record = CreateRecord();
            record.RollsMade = NoRolls;
            record.Dice = new List<RolledDieRecord>();

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.True(isValidResult);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void IsValid_PlayerWithoutName_ReturnsFalse(string playerName)
        {
            GameCheckpointRecord record = CreateRecord();
            record.Players[FirstIndex].PlayerName = playerName;

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Theory]
        [InlineData(NoFace)]
        [InlineData(TooHighFace)]
        [InlineData(FarTooHighFace)]
        [InlineData(NegativeFace)]
        public void IsValid_DieThatIsNotAFace_ReturnsFalse(int faceValue)
        {
            GameCheckpointRecord record = CreateRecord();
            record.Dice[FirstIndex].Value = faceValue;

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Fact]
        public void IsValid_FourDiceAfterARoll_ReturnsFalse()
        {
            GameCheckpointRecord record = CreateRecord();
            record.Dice.RemoveAt(FirstIndex);

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Theory]
        [InlineData(NegativeRolls)]
        [InlineData(TooManyRolls)]
        [InlineData(FarTooManyRolls)]
        public void IsValid_RollsOutOfRange_ReturnsFalse(int rollsMade)
        {
            GameCheckpointRecord record = CreateRecord();
            record.RollsMade = rollsMade;

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Fact]
        public void IsValid_GameWithoutPlayers_ReturnsFalse()
        {
            GameCheckpointRecord record = CreateRecord();
            record.Players.Clear();

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Theory]
        [InlineData(NegativePoints)]
        [InlineData(TooManyPoints)]
        [InlineData(FarTooManyPoints)]
        public void IsValid_PointsOutOfRange_ReturnsFalse(int points)
        {
            GameCheckpointRecord record = CreateRecord();
            record.Players[FirstIndex].Scores[FirstIndex].Points = points;

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Theory]
        [InlineData(NegativeBonus)]
        [InlineData(TooManyBonuses)]
        public void IsValid_YachtBonusesOutOfRange_ReturnsFalse(int yachtBonusCount)
        {
            GameCheckpointRecord record = CreateRecord();
            record.Players[FirstIndex].YachtBonusCount = yachtBonusCount;

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Fact]
        public void IsValid_MoreScoresThanBoxes_ReturnsFalse()
        {
            GameCheckpointRecord record = CreateRecord();
            record.Players[FirstIndex].Scores = Enumerable.Range(FirstIndex, TooManyScores)
                .Select(scoreIndex => CreateScore())
                .ToList();

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Theory]
        [InlineData(NumericSpeed)]
        [InlineData(UnknownSpeed)]
        public void IsValid_SpeedThatDoesNotExist_ReturnsFalse(string speed)
        {
            GameCheckpointRecord record = CreateRecord();
            record.Speed = speed;

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.False(isValidResult);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void IsValid_GameWithoutSpeed_ReturnsTrue(string speed)
        {
            GameCheckpointRecord record = CreateRecord();
            record.Speed = speed;

            bool isValidResult = SavedGameRules.IsValid(record);

            Assert.True(isValidResult);
        }

        private static GameCheckpointRecord CreateRecord()
        {
            var record = new GameCheckpointRecord
            {
                RoomCode = RoomCode,
                Speed = NormalSpeed,
                CurrentPlayerName = HostName,
                RollsMade = OneRollMade,
                Dice = _dice
                    .Select((faceValue, dieIndex) => CreateDie(dieIndex, faceValue))
                    .ToList(),
                Players = new List<CheckpointPlayerRecord>
                {
                    CreatePlayer(HostName),
                    CreatePlayer(FriendName)
                }
            };

            return record;
        }

        private static RolledDieRecord CreateDie(int dieIndex, int faceValue)
        {
            var die = new RolledDieRecord { Position = dieIndex + FirstPosition, Value = faceValue };

            return die;
        }

        private static CheckpointPlayerRecord CreatePlayer(string name)
        {
            var player = new CheckpointPlayerRecord
            {
                PlayerName = name,
                Scores = new List<ScoreRecord> { CreateScore() }
            };

            return player;
        }

        private static ScoreRecord CreateScore()
        {
            var score = new ScoreRecord { CategoryName = OnesName, Points = ValidPoints, IsUsed = true };

            return score;
        }
    }
}
