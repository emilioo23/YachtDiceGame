using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Saves the games in progress of registered players after every move, so they can go on after a restart of
    /// the server. A state is saved only when it is newer than the last one that was sent to the database.
    /// </summary>
    public sealed class GameCheckpointService : IGameCheckpointService, IGameCheckpointReader
    {
        private const int FirstDiePosition = 1;
        private const int NoPoints = 0;
        private const int NoVersion = 0;

        private readonly IPlayerLookup _playerLookup;
        private readonly IGameCheckpointRepository _checkpointRepository;
        private readonly AppLogger _logger;
        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, RoomSettings> _trackedRooms =
            new Dictionary<string, RoomSettings>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _savedVersions =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="GameCheckpointService"/> class.
        /// </summary>
        /// <param name="playerLookup">The accounts, to know whether every player is registered.</param>
        /// <param name="checkpointRepository">The repository where the games in progress are saved.</param>
        public GameCheckpointService(
            IPlayerLookup playerLookup,
            IGameCheckpointRepository checkpointRepository)
        {
            _playerLookup = playerLookup
                ?? throw new ArgumentNullException(nameof(playerLookup),
                    LogMessages.GameCheckpointNullDependencyMessage);
            _checkpointRepository = checkpointRepository
                ?? throw new ArgumentNullException(nameof(checkpointRepository),
                    LogMessages.GameCheckpointNullDependencyMessage);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Starts saving the game of a room if every player has an account. Games with guests or computer players
        /// are not saved, because those players cannot be found again after the restart.
        /// </summary>
        /// <param name="room">Room whose game just started.</param>
        /// <returns>True if the game of the room will be saved.</returns>
        /// <exception cref="ArgumentNullException">The room is null.</exception>
        /// <exception cref="DataAccessException">The accounts could not be checked.</exception>
        public bool Track(RoomDetails room)
        {
            if (room == null)
            {
                throw new ArgumentNullException(nameof(room), LogMessages.NullRoomMessage);
            }

            Func<RoomPlayer, bool> isRegisteredPerson =
                player => !player.IsComputer && _playerLookup.FindByName(player.DisplayName).Any();
            bool canBeSaved = room.Players.Any() && room.Players.All(isRegisteredPerson);

            if (canBeSaved)
            {
                lock (_syncRoot)
                {
                    _trackedRooms[room.Code] = room.Settings;
                    _savedVersions[room.Code] = NoVersion;
                }
            }

            return canBeSaved;
        }

        /// <summary>
        /// Saves the current state of a game whose room is being saved. A finished game is not saved.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="snapshot">Current state of the game.</param>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        /// <exception cref="DataAccessException">The game could not be saved.</exception>
        public void Save(string roomCode, GameSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot), LogMessages.NullSnapshotMessage);
            }

            RoomSettings settings;
            bool shouldSave;

            lock (_syncRoot)
            {
                shouldSave = _trackedRooms.TryGetValue(roomCode, out settings)
                    && snapshot.Version > _savedVersions[roomCode]
                    && !snapshot.IsFinished;

                if (shouldSave)
                {
                    _savedVersions[roomCode] = snapshot.Version;
                }
            }

            if (shouldSave)
            {
                _checkpointRepository.Save(CreateRecord(roomCode, settings, snapshot));
                RemoveIfForgotten(roomCode);
            }
        }

        /// <summary>
        /// Stops saving the game of a room and removes what was saved, for example because the game finished.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <exception cref="DataAccessException">The saved game could not be removed.</exception>
        public void Forget(string roomCode)
        {
            bool isTracked;

            lock (_syncRoot)
            {
                isTracked = _trackedRooms.Remove(roomCode);
                _savedVersions.Remove(roomCode);
            }

            if (isTracked)
            {
                _checkpointRepository.Remove(roomCode);
            }
        }

        /// <summary>
        /// Removes what was saved of the game of a room, unless the room is playing another game that is being
        /// saved. Without this, a restart of the server would restore a game that already finished.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <exception cref="DataAccessException">The saved game could not be removed.</exception>
        public void RemoveIfForgotten(string roomCode)
        {
            bool isForgotten;

            lock (_syncRoot)
            {
                isForgotten = !_trackedRooms.ContainsKey(roomCode);
            }

            if (isForgotten)
            {
                _checkpointRepository.Remove(roomCode);
            }
        }

        /// <summary>
        /// Reads every saved game so the server can restore it, and keeps saving those games. A saved game whose
        /// data is not valid is removed and is not returned.
        /// </summary>
        /// <returns>The valid saved games, or an empty list if there is none.</returns>
        /// <exception cref="DataAccessException">The saved games could not be read.</exception>
        public List<GameSnapshot> LoadAll()
        {
            List<GameCheckpointRecord> checkpointRecords = _checkpointRepository.FindAllCheckpoints();
            Func<GameCheckpointRecord, bool> isValid = SavedGameRules.IsValid;
            List<GameCheckpointRecord> validRecords = checkpointRecords.Where(isValid).ToList();

            DiscardInvalid(checkpointRecords.Except(validRecords));

            List<GameSnapshot> games = validRecords.Select(ToSavedGame).ToList();

            lock (_syncRoot)
            {
                foreach (GameSnapshot game in games)
                {
                    _trackedRooms[game.RoomCode] = game.Settings;
                    _savedVersions[game.RoomCode] = NoVersion;
                }
            }

            return games;
        }

        private void DiscardInvalid(IEnumerable<GameCheckpointRecord> invalidRecords)
        {
            foreach (GameCheckpointRecord checkpointRecord in invalidRecords.ToList())
            {
                try
                {
                    _checkpointRepository.Remove(checkpointRecord.RoomCode);
                    _logger.Warning(LogMessages.SavedGameDiscardedLogMessage);
                }
                catch (DataAccessException ex)
                {
                    _logger.Error(ex, LogMessages.SavedGameNotDiscardedLogMessage);
                }
            }
        }

        private static GameCheckpointRecord CreateRecord(string roomCode, RoomSettings settings, GameSnapshot snapshot)
        {
            Func<PlayerSnapshot, bool> isCurrentPlayer = player => player.PlayerId == snapshot.CurrentPlayerId;
            PlayerSnapshot currentPlayer = snapshot.Players.FirstOrDefault(isCurrentPlayer);
            var checkpointRecord = new GameCheckpointRecord
            {
                RoomCode = roomCode,
                RoomName = settings.Name,
                MaxPlayers = settings.MaxPlayers,
                IsPrivate = settings.IsPrivate,
                Speed = settings.Speed.ToString(),
                Players = snapshot.Players.Select(ToPlayerRecord).ToList()
            };

            if (currentPlayer != null)
            {
                checkpointRecord.CurrentPlayerName = currentPlayer.Name;
                checkpointRecord.RollsMade = YachtGame.RollsPerTurn - snapshot.RollsLeft;
                checkpointRecord.Dice = CreateDice(snapshot);
            }

            return checkpointRecord;
        }

        private static List<RolledDieRecord> CreateDice(GameSnapshot snapshot)
        {
            var dice = new List<RolledDieRecord>();

            for (int dieIndex = 0; dieIndex < snapshot.Dice.Count; dieIndex++)
            {
                dice.Add(new RolledDieRecord
                {
                    Position = dieIndex + FirstDiePosition,
                    Value = snapshot.Dice[dieIndex],
                    IsHeld = snapshot.HeldDice[dieIndex]
                });
            }

            return dice;
        }

        private static CheckpointPlayerRecord ToPlayerRecord(PlayerSnapshot player)
        {
            Func<ScoreEntry, bool> isFilled = scoreEntry => scoreEntry.IsFilled;

            var playerRecord = new CheckpointPlayerRecord
            {
                PlayerName = player.Name,
                HasForfeited = player.HasForfeited,
                HasUpperBonus = player.UpperBonus > NoPoints,
                YachtBonusCount = player.YachtBonus / ScoreCard.YachtBonusPoints,
                Scores = player.Scores.Where(isFilled).Select(ToScoreRecord).ToList()
            };

            return playerRecord;
        }

        private static ScoreRecord ToScoreRecord(ScoreEntry scoreEntry)
        {
            var scoreRecord = new ScoreRecord
            {
                CategoryName = scoreEntry.Category.ToString(),
                Points = scoreEntry.Points,
                IsUsed = true
            };

            return scoreRecord;
        }

        private static GameSnapshot ToSavedGame(GameCheckpointRecord checkpointRecord)
        {
            Enum.TryParse(checkpointRecord.Speed, out GameSpeed speed);
            var game = new GameSnapshot
            {
                RoomCode = checkpointRecord.RoomCode,
                Settings = new RoomSettings
                {
                    MaxPlayers = checkpointRecord.MaxPlayers,
                    IsPrivate = checkpointRecord.IsPrivate,
                    Speed = speed,
                    Name = checkpointRecord.RoomName ?? string.Empty
                },
                RollsLeft = YachtGame.RollsPerTurn - checkpointRecord.RollsMade
            };

            foreach (PlayerSnapshot player in checkpointRecord.Players.Select(ToSavedPlayer))
            {
                game.Players.Add(player);
            }

            foreach (RolledDieRecord die in checkpointRecord.Dice)
            {
                game.Dice.Add(die.Value);
                game.HeldDice.Add(die.IsHeld);
            }

            game.CurrentPlayerId = FindSavedCurrentPlayerId(game, checkpointRecord.CurrentPlayerName);

            return game;
        }

        private static string FindSavedCurrentPlayerId(GameSnapshot game, string currentPlayerName)
        {
            Func<PlayerSnapshot, bool> isCurrentPlayer = player => IsSavedCurrentPlayer(player, currentPlayerName);
            PlayerSnapshot currentPlayer = game.Players.FirstOrDefault(isCurrentPlayer);

            return currentPlayer == null ? string.Empty : currentPlayer.PlayerId;
        }

        private static bool IsSavedCurrentPlayer(PlayerSnapshot player, string currentPlayerName)
        {
            bool hasSavedName = string.Equals(player.Name, currentPlayerName, StringComparison.OrdinalIgnoreCase);

            return !player.HasForfeited && hasSavedName;
        }

        private static PlayerSnapshot ToSavedPlayer(CheckpointPlayerRecord playerRecord)
        {
            var player = new PlayerSnapshot(GameRoom.CreatePlayerId(), playerRecord.PlayerName, false)
            {
                HasForfeited = playerRecord.HasForfeited,
                YachtBonus = playerRecord.YachtBonusCount * ScoreCard.YachtBonusPoints
            };

            foreach (ScoreRecord score in playerRecord.Scores)
            {
                if (Enum.TryParse(score.CategoryName, out ScoreCategory category))
                {
                    player.Scores.Add(new ScoreEntry(category, true, score.Points));
                }
            }

            return player;
        }
    }
}
