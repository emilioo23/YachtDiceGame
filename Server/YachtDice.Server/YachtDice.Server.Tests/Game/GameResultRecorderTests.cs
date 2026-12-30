using System;
using System.Linq;
using Xunit;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Game
{
    /// <summary>
    /// Rules to save the result of a finished game: only the registered players are saved, the one who left
    /// is marked as abandoned and cannot win, an annulled game is saved without a winner, nothing is saved
    /// when no registered player took part, and the experience earned is added to the account.
    /// </summary>
    public class GameResultRecorderTests
    {
        private const string EmilioName = "Emilio23";
        private const string GabrielName = "gabrielhernandez";
        private const string GuestName = "Invitado";
        private const string GabrielOtherName = "Gabriel";
        private const string OtherGuestName = "Invitado2";
        private const int EmilioId = 1;
        private const int GabrielId = 2;
        private const int WinnerTotal = 250;
        private const int LoserTotal = 180;
        private const int RoomMaxPlayers = 3;
        private const int NoExperience = 0;
        private const int NegativeExperience = -1;
        private const int PreviousExperience = 150;
        private const int ExperienceGained = 280;
        private const int ExperienceAfterTheGame = 430;
        private const int UpperBonusPoints = 35;
        private const int YachtPoints = 50;

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly InMemoryGameHistoryRepository _history = new InMemoryGameHistoryRepository();
        private readonly GameResultRecorder _recorder;
        private readonly RoomSettings _settings = new RoomSettings { MaxPlayers = RoomMaxPlayers, IsPrivate = true };

        /// <summary>
        /// Prepares the recorder with two registered accounts, Emilio and Gabriel.
        /// </summary>
        public GameResultRecorderTests()
        {
            _recorder = new GameResultRecorder(_players, _history);
            _players.Add(new Player { Id = EmilioId, DisplayName = EmilioName, Username = EmilioName });
            _players.Add(new Player { Id = GabrielId, DisplayName = GabrielOtherName, Username = GabrielName });
        }

        [Fact]
        public void Constructor_NullPlayerRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new GameResultRecorder(null, _history));
        }

        [Fact]
        public void Constructor_NullHistoryRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new GameResultRecorder(_players, null));
        }

        [Fact]
        public void Record_PlayerWithExperience_AddsTheGainToTheExperience()
        {
            _players.FindByName(GabrielName).Single().XP = PreviousExperience;
            PlayerResultRecord gabrielResultExpected = CreateWinnerResult(GabrielId, WinnerTotal);
            gabrielResultExpected.Experience = ExperienceAfterTheGame;
            PlayerSnapshot gabriel = CreateWinner(GabrielName, WinnerTotal, true);
            gabriel.ExperienceGained = ExperienceGained;

            _recorder.Record(_settings, CreateSnapshot(gabriel));

            PlayerResultRecord gabrielResult = _history.SavedResults.Single().Players.Single();
            Assert.Equivalent(gabrielResultExpected, gabrielResult);
        }

        [Fact]
        public void Record_PlayerWithNegativeExperience_SavesOnlyTheGain()
        {
            _players.FindByName(GabrielName).Single().XP = NegativeExperience;
            PlayerSnapshot gabriel = CreateWinner(GabrielName, WinnerTotal, true);
            gabriel.ExperienceGained = ExperienceGained;

            _recorder.Record(_settings, CreateSnapshot(gabriel));

            PlayerResultRecord gabrielResult = _history.SavedResults.Single().Players.Single();
            Assert.Equal(ExperienceGained, gabrielResult.Experience);
        }

        [Fact]
        public void Record_PlayerWithTheLargestExperience_KeepsTheLargestExperience()
        {
            _players.FindByName(GabrielName).Single().XP = int.MaxValue;
            PlayerSnapshot gabriel = CreateWinner(GabrielName, WinnerTotal, true);
            gabriel.ExperienceGained = ExperienceGained;

            _recorder.Record(_settings, CreateSnapshot(gabriel));

            PlayerResultRecord gabrielResult = _history.SavedResults.Single().Players.Single();
            Assert.Equal(int.MaxValue, gabrielResult.Experience);
        }

        [Fact]
        public void Record_PlayerWithScores_SavesTheScorecardOfThePlayer()
        {
            PlayerSnapshot emilio = CreateWinner(EmilioName, WinnerTotal, true);
            emilio.UpperBonus = UpperBonusPoints;
            emilio.YachtBonus = ScoreCard.YachtBonusPoints;
            emilio.Scores.Add(new ScoreEntry(ScoreCategory.Yacht, true, YachtPoints));
            var scorecardExpected = new
            {
                HasUpperBonus = true,
                YachtBonusCount = 1,
                Scores = new[]
                {
                    new { CategoryName = ScoreCategory.Yacht.ToString(), Points = YachtPoints, IsUsed = true }
                }
            };

            _recorder.Record(_settings, CreateSnapshot(emilio));

            PlayerResultRecord scorecardResult = _history.SavedResults.Single().Players.Single();

            Assert.Equivalent(scorecardExpected, scorecardResult);
        }

        [Fact]
        public void Record_NullSettings_ThrowsArgumentNullException()
        {
            GameSnapshot snapshot = CreateSnapshot();

            Assert.Throws<ArgumentNullException>(() => _recorder.Record(null, snapshot));
        }

        [Fact]
        public void Record_NullSnapshot_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _recorder.Record(_settings, null));
        }

        [Fact]
        public void Record_TwoRegisteredPlayers_SavesTheWinnerAndTheLoser()
        {
            GameResultRecord savedResultExpected = CreateExpectedResult(EmilioId);
            savedResultExpected.Players.Add(CreateWinnerResult(EmilioId, WinnerTotal));
            savedResultExpected.Players.Add(CreateResult(GabrielId, LoserTotal, PlayerResultStatus.Completed));
            GameSnapshot snapshot = CreateSnapshot(
                CreateWinner(EmilioName, WinnerTotal, true),
                CreatePlayer(GabrielName, LoserTotal, true));

            _recorder.Record(_settings, snapshot);

            Assert.Equivalent(new[] { savedResultExpected }, _history.SavedResults, strict: true);
        }

        [Fact]
        public void Record_GuestAndRegisteredPlayer_LeavesTheGuestOut()
        {
            GameResultRecord savedResultExpected = CreateExpectedResult(EmilioId);
            savedResultExpected.Players.Add(CreateResult(EmilioId, LoserTotal, PlayerResultStatus.Completed));
            GameSnapshot snapshot = CreateSnapshot(
                CreateWinner(GuestName, WinnerTotal, true),
                CreatePlayer(EmilioName, LoserTotal, true));

            _recorder.Record(_settings, snapshot);

            Assert.Equivalent(new[] { savedResultExpected }, _history.SavedResults, strict: true);
        }

        [Fact]
        public void Record_ComputerAndRegisteredPlayer_LeavesTheComputerOut()
        {
            GameResultRecord savedResultExpected = CreateExpectedResult(GabrielId);
            savedResultExpected.Players.Add(CreateResult(GabrielId, LoserTotal, PlayerResultStatus.Completed));
            savedResultExpected.HasComputer = true;
            PlayerSnapshot computer = CreateWinner(EmilioName, WinnerTotal, true);
            computer.IsComputer = true;

            _recorder.Record(_settings, CreateSnapshot(computer, CreatePlayer(GabrielName, LoserTotal, true)));

            Assert.Equivalent(savedResultExpected.Players, _history.SavedResults.Single().Players, strict: true);
        }

        [Fact]
        public void Record_OnlyGuests_SavesNothing()
        {
            GameSnapshot snapshot = CreateSnapshot(
                CreateWinner(GuestName, WinnerTotal, true),
                CreatePlayer(OtherGuestName, LoserTotal, true));

            _recorder.Record(_settings, snapshot);

            Assert.Empty(_history.SavedResults);
        }

        [Fact]
        public void Record_WinnerWhoLeft_IsSavedAsAbandonedAndNotAsWinner()
        {
            GameResultRecord savedResultExpected = CreateExpectedResult(EmilioId);
            savedResultExpected.Players.Add(CreateResult(EmilioId, WinnerTotal, PlayerResultStatus.Abandoned));
            savedResultExpected.Players.Add(CreateResult(GabrielId, LoserTotal, PlayerResultStatus.Completed));
            GameSnapshot snapshot = CreateSnapshot(
                CreateWinner(EmilioName, WinnerTotal, false),
                CreatePlayer(GabrielName, LoserTotal, true));

            _recorder.Record(_settings, snapshot);

            Assert.Equivalent(new[] { savedResultExpected }, _history.SavedResults, strict: true);
        }

        [Fact]
        public void Record_AnnulledGame_SavesEveryPlayerAsAnnulledAndWithoutWinner()
        {
            GameResultRecord savedResultExpected = CreateExpectedResult(EmilioId);
            savedResultExpected.IsAnnulled = true;
            savedResultExpected.Players.Add(CreateResult(EmilioId, WinnerTotal, PlayerResultStatus.Annulled));
            savedResultExpected.Players.Add(CreateResult(GabrielId, LoserTotal, PlayerResultStatus.Annulled));
            GameSnapshot snapshot = CreateSnapshot(
                CreatePlayer(EmilioName, WinnerTotal, true),
                CreatePlayer(GabrielName, LoserTotal, false));
            snapshot.IsAnnulled = true;

            _recorder.Record(_settings, snapshot);

            Assert.Equivalent(new[] { savedResultExpected }, _history.SavedResults, strict: true);
        }

        [Fact]
        public void Record_TwoNamesOfTheSameAccount_SavesTheAccountOnce()
        {
            GameResultRecord savedResultExpected = CreateExpectedResult(GabrielId);
            savedResultExpected.Players.Add(CreateWinnerResult(GabrielId, WinnerTotal));
            GameSnapshot snapshot = CreateSnapshot(
                CreateWinner(GabrielName, WinnerTotal, true),
                CreatePlayer(GabrielOtherName, LoserTotal, true));

            _recorder.Record(_settings, snapshot);

            Assert.Equivalent(new[] { savedResultExpected }, _history.SavedResults, strict: true);
        }

        private static GameResultRecord CreateExpectedResult(int hostPlayerId)
        {
            return new GameResultRecord { HostPlayerId = hostPlayerId, MaxPlayers = RoomMaxPlayers, IsPrivate = true };
        }

        private static PlayerResultRecord CreateResult(int playerId, int finalScore, PlayerResultStatus status)
        {
            return new PlayerResultRecord
            {
                PlayerId = playerId,
                FinalScore = finalScore,
                IsWinner = false,
                Status = status,
                Experience = NoExperience
            };
        }

        private static PlayerResultRecord CreateWinnerResult(int playerId, int finalScore)
        {
            PlayerResultRecord winnerResult = CreateResult(playerId, finalScore, PlayerResultStatus.Completed);
            winnerResult.IsWinner = true;
            return winnerResult;
        }

        private static PlayerSnapshot CreatePlayer(string name, int total, bool isPresent)
        {
            return new PlayerSnapshot(name, name, isPresent) { Total = total, IsWinner = false };
        }

        private static PlayerSnapshot CreateWinner(string name, int total, bool isPresent)
        {
            PlayerSnapshot player = CreatePlayer(name, total, isPresent);
            player.IsWinner = true;
            return player;
        }

        private static GameSnapshot CreateSnapshot(params PlayerSnapshot[] players)
        {
            var snapshot = new GameSnapshot { IsFinished = true };

            foreach (PlayerSnapshot player in players)
            {
                snapshot.Players.Add(player);
            }

            return snapshot;
        }
    }
}
