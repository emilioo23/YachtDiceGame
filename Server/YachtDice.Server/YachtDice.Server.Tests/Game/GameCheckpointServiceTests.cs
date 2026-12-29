using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Moderation;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Tests.InMemory;
using Player = YachtDice.Server.Data.Player;

namespace YachtDice.Server.Tests.Game
{
    /// <summary>
    /// Games in progress of registered players that are saved after every move, so they can go on after a restart
    /// of the server.
    /// </summary>
    public class GameCheckpointServiceTests
    {
        private const string HostName = "Emilio";
        private const string FriendName = "Gabriel";
        private const string GuestName = "Invitado";
        private const string LeftoverRoomCode = "ROOM01";
        private const string OtherRoomCode = "ROOM02";
        private const string Separator = ", ";
        private const int HostAccountId = 1;
        private const int FriendAccountId = 2;
        private const int TurnSeconds = 60;
        private const int OneRollMade = 1;
        private const int TwoRollsLeft = 2;
        private const int OneSave = 1;
        private const int FirstDiePosition = 1;
        private const int FirstIndex = 0;
        private const int FarTooHighFace = 9;

        private static readonly int[] _littleStraightDice = { 1, 2, 3, 4, 5 };
        private static readonly bool[] _noHeldDice = { false, false, false, false, false };

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly InMemoryGameCheckpointRepository _checkpoints = new InMemoryGameCheckpointRepository();
        private readonly RoomManager _roomManager = new RoomManager(
            new InMemoryAvatarLookup(),
            new OffensiveWordFilter(new string[0]));
        private readonly GameManager _gameManager;
        private readonly GameCheckpointService _service;

        /// <summary>
        /// Prepares two registered players, a game that always rolls a little straight and the service.
        /// </summary>
        public GameCheckpointServiceTests()
        {
            var secondsBySpeed = new Dictionary<GameSpeed, int>
            {
                { GameSpeed.Normal, TurnSeconds },
                { GameSpeed.Fast, TurnSeconds }
            };

            _players.Add(new Player { Id = HostAccountId, DisplayName = HostName });
            _players.Add(new Player { Id = FriendAccountId, DisplayName = FriendName });
            _gameManager = new GameManager(new InMemoryDieRoller(_littleStraightDice),
                new TurnDuration(secondsBySpeed));
            _service = new GameCheckpointService(_players, _checkpoints);
        }

        [Fact]
        public void Track_EveryPlayerHasAnAccount_ReturnsTrue()
        {
            bool isTracked = _service.Track(CreateRoom(FriendName));

            Assert.True(isTracked);
        }

        [Fact]
        public void Track_RoomWithAGuest_ReturnsFalse()
        {
            bool isTracked = _service.Track(CreateRoom(GuestName));

            Assert.False(isTracked);
        }

        [Fact]
        public void Track_RoomWithAComputerPlayer_ReturnsFalse()
        {
            RoomResult createdRoom = _roomManager.CreateRoom(HostName);
            RoomResult withComputer = _roomManager.AddComputer(
                new RoomMember(createdRoom.Room.Code, createdRoom.PlayerId),
                ComputerDifficulty.Normal);

            bool isTracked = _service.Track(withComputer.Room);

            Assert.False(isTracked);
        }

        [Fact]
        public void Save_TrackedGameAfterARoll_SavesTheDiceAndThePlayerWithTheTurn()
        {
            RoomDetails room = CreateRoom(FriendName);
            _service.Track(room);
            GameSnapshot snapshot = StartAndRoll(room);
            var checkpointExpected = new
            {
                CurrentPlayerName = HostName,
                RollsMade = OneRollMade,
                Dice = _littleStraightDice
                    .Select((faceValue, dieIndex) => new { Position = dieIndex + FirstDiePosition, Value = faceValue })
                    .ToArray()
            };

            _service.Save(room.Code, snapshot);

            GameCheckpointRecord checkpointResult = _checkpoints.Find(room.Code);

            Assert.Equivalent(checkpointExpected, checkpointResult);
        }

        [Fact]
        public void Save_GameThatIsNotTracked_SavesNothing()
        {
            RoomDetails room = CreateRoom(FriendName);
            GameSnapshot snapshot = StartAndRoll(room);

            _service.Save(room.Code, snapshot);

            Assert.Null(_checkpoints.Find(room.Code));
        }

        [Fact]
        public void Save_OlderState_DoesNotReplaceTheNewerOne()
        {
            RoomDetails room = CreateRoom(FriendName);
            _service.Track(room);
            GameSnapshot olderSnapshot = StartGame(room);
            GameSnapshot newerSnapshot = Roll(room);

            _service.Save(room.Code, newerSnapshot);
            _service.Save(room.Code, olderSnapshot);

            Assert.Equal(OneSave, _checkpoints.SaveCount);
        }

        [Fact]
        public void Forget_TrackedGame_RemovesTheSavedGame()
        {
            RoomDetails room = CreateRoom(FriendName);
            _service.Track(room);
            _service.Save(room.Code, StartAndRoll(room));

            _service.Forget(room.Code);

            Assert.Null(_checkpoints.Find(room.Code));
        }

        [Fact]
        public void LoadAll_SavedGame_KeepsThePlayersInTheOrderOfTheTurnsAndTheDice()
        {
            RoomDetails room = CreateRoom(FriendName);
            _service.Track(room);
            _service.Save(room.Code, StartAndRoll(room));
            var gameExpected = new
            {
                RoomCode = room.Code,
                RollsLeft = TwoRollsLeft,
                Dice = string.Join(Separator, _littleStraightDice),
                HeldDice = string.Join(Separator, _noHeldDice),
                Players = string.Join(Separator, HostName, FriendName)
            };

            GameSnapshot game = new GameCheckpointService(_players, _checkpoints).LoadAll().Single();
            var gameResult = new
            {
                game.RoomCode,
                game.RollsLeft,
                Dice = string.Join(Separator, game.Dice),
                HeldDice = string.Join(Separator, game.HeldDice),
                Players = string.Join(Separator, game.Players.Select(player => player.Name))
            };

            Assert.Equal(gameExpected, gameResult);
        }

        [Fact]
        public void LoadAll_SavedGame_MarksThePlayerWithTheTurnAsTheCurrentPlayer()
        {
            RoomDetails room = CreateRoom(FriendName);
            _service.Track(room);
            _service.Save(room.Code, StartAndRoll(room));

            GameSnapshot game = new GameCheckpointService(_players, _checkpoints).LoadAll().Single();

            Assert.Equal(game.Players.First().PlayerId, game.CurrentPlayerId);
        }

        [Fact]
        public void LoadAll_SavedGameWithADieThatIsNotAFace_DoesNotReturnTheGame()
        {
            GameCheckpointRecord record = CreateSavedRecord();
            record.Dice[FirstIndex].Value = FarTooHighFace;
            _checkpoints.Save(record);

            List<GameSnapshot> gamesResult = new GameCheckpointService(_players, _checkpoints).LoadAll();

            Assert.Empty(gamesResult);
        }

        [Fact]
        public void LoadAll_SavedGameWithADieThatIsNotAFace_RemovesTheSavedGame()
        {
            GameCheckpointRecord record = CreateSavedRecord();
            record.Dice[FirstIndex].Value = FarTooHighFace;
            _checkpoints.Save(record);

            new GameCheckpointService(_players, _checkpoints).LoadAll();

            Assert.Null(_checkpoints.Find(LeftoverRoomCode));
        }

        [Fact]
        public void LoadAll_InvalidGameThatCannotBeRemoved_StillReturnsTheOtherGame()
        {
            GameCheckpointRecord invalidRecord = CreateSavedRecord();
            invalidRecord.Dice[FirstIndex].Value = FarTooHighFace;
            GameCheckpointRecord validRecord = CreateSavedRecord();
            validRecord.RoomCode = OtherRoomCode;
            _checkpoints.Save(invalidRecord);
            _checkpoints.Save(validRecord);
            _checkpoints.IsBroken = true;

            List<GameSnapshot> games = new GameCheckpointService(_players, _checkpoints).LoadAll();

            Assert.Equal(OtherRoomCode, games.Single().RoomCode);
        }

        [Fact]
        public void LoadAll_SavedGameWithPossibleData_ReturnsTheGame()
        {
            _checkpoints.Save(CreateSavedRecord());

            List<GameSnapshot> gamesResult = new GameCheckpointService(_players, _checkpoints).LoadAll();

            Assert.Single(gamesResult);
        }

        [Fact]
        public void Track_NullRoom_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _service.Track(null));
        }

        [Fact]
        public void Constructor_NullPlayerRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new GameCheckpointService(null, _checkpoints));
        }

        [Fact]
        public void Constructor_NullCheckpointRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new GameCheckpointService(_players, null));
        }

        [Fact]
        public void RemoveIfForgotten_GameThatStayedSaved_RemovesIt()
        {
            _checkpoints.Save(new GameCheckpointRecord { RoomCode = LeftoverRoomCode });

            _service.RemoveIfForgotten(LeftoverRoomCode);

            Assert.Null(_checkpoints.Find(LeftoverRoomCode));
        }

        [Fact]
        public void RemoveIfForgotten_RoomThatPlaysAnotherGame_KeepsIt()
        {
            RoomDetails room = CreateRoom(FriendName);
            _service.Track(room);
            _service.Save(room.Code, StartAndRoll(room));

            _service.RemoveIfForgotten(room.Code);

            Assert.NotNull(_checkpoints.Find(room.Code));
        }

        private static GameCheckpointRecord CreateSavedRecord()
        {
            var record = new GameCheckpointRecord
            {
                RoomCode = LeftoverRoomCode,
                CurrentPlayerName = HostName,
                RollsMade = OneRollMade,
                Dice = _littleStraightDice
                    .Select((faceValue, dieIndex) => new RolledDieRecord
                    {
                        Position = dieIndex + FirstDiePosition,
                        Value = faceValue
                    })
                    .ToList(),
                Players = new List<CheckpointPlayerRecord>
                {
                    new CheckpointPlayerRecord { PlayerName = HostName },
                    new CheckpointPlayerRecord { PlayerName = FriendName }
                }
            };

            return record;
        }

        private RoomDetails CreateRoom(string secondPlayerName)
        {
            RoomResult createdRoom = _roomManager.CreateRoom(HostName);
            RoomResult joinedRoom = _roomManager.Join(createdRoom.Room.Code, secondPlayerName);

            return joinedRoom.Room;
        }

        private GameSnapshot StartGame(RoomDetails room)
        {
            IEnumerable<GameParticipant> participants =
                room.Players.Select(player => new GameParticipant(player.Id, player.DisplayName));

            return _gameManager.Start(room.Code, participants, GameSpeed.Normal);
        }

        private GameSnapshot Roll(RoomDetails room)
        {
            var member = new RoomMember(room.Code, room.Players.First().Id);
            GameActionResult rollResult = _gameManager.Roll(member, _noHeldDice);

            return rollResult.Snapshot;
        }

        private GameSnapshot StartAndRoll(RoomDetails room)
        {
            StartGame(room);

            return Roll(room);
        }
    }
}
