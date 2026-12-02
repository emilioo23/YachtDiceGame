using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Saves the games in progress of registered players after every move, so they can go on after a restart of
    /// the server. A state is saved only when it is newer than the last one that was sent to the database.
    /// </summary>
    public sealed class GameCheckpointService
    {
        private const int FirstDiePosition = 1;
        private const int NoPoints = 0;
        private const int NoVersion = 0;

        private readonly IPlayerRepository _playerRepository;
        private readonly IGameCheckpointRepository _checkpointRepository;
        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, RoomSettings> _trackedRooms =
            new Dictionary<string, RoomSettings>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _savedVersions =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="GameCheckpointService"/> class.
        /// </summary>
        /// <param name="playerRepository">The accounts, to know whether every player is registered.</param>
        /// <param name="checkpointRepository">The repository where the games in progress are saved.</param>
        public GameCheckpointService(
            IPlayerRepository playerRepository,
            IGameCheckpointRepository checkpointRepository)
        {
            _playerRepository = playerRepository
                ?? throw new ArgumentNullException(nameof(playerRepository),
                    LogMessages.GameCheckpointNullDependencyMessage);
            _checkpointRepository = checkpointRepository
                ?? throw new ArgumentNullException(nameof(checkpointRepository),
                    LogMessages.GameCheckpointNullDependencyMessage);
        }

        /// <summary>
        /// Starts saving the game of a room if every player has an account. Games with guests or computer players
        /// are not saved, because those players cannot be found again after the restart.
        /// </summary>
        /// <param name="room">Room whose game just started.</param>
        /// <returns>True if the game of the room will be saved.</returns>
        /// <exception cref="System.ArgumentNullException">The room is null.</exception>
        /// <exception cref="Data.Exceptions.DataAccessException">The accounts could not be checked.</exception>
        public bool Track(RoomDetails room)
        {
            if (room == null)
            {
                throw new ArgumentNullException(nameof(room), LogMessages.NullRoomMessage);
            }

            Func<RoomPlayer, bool> isRegisteredPerson =
                player => !player.IsComputer && _playerRepository.FindByName(player.DisplayName).Any();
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
        /// <exception cref="System.ArgumentNullException">The snapshot is null.</exception>
        /// <exception cref="Data.Exceptions.DataAccessException">The game could not be saved.</exception>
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
        /// <exception cref="Data.Exceptions.DataAccessException">The saved game could not be removed.</exception>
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
        /// Reads every saved game so the server can restore it, and keeps saving those games.
        /// </summary>
        /// <returns>The saved games, or an empty list if there is none.</returns>
        /// <exception cref="Data.Exceptions.DataAccessException">The saved games could not be read.</exception>
        public List<GameSnapshot> LoadAll()
        {
            List<GameSnapshot> games = _checkpointRepository.FindAll().Select(ToSavedGame).ToList();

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

        private void RemoveIfForgotten(string roomCode)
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

        private static GameCheckpointRecord CreateRecord(string roomCode, RoomSettings settings, GameSnapshot snapshot)
        {
            Func<PlayerSnapshot, bool> isCurrentPlayer = player => player.PlayerId == snapshot.CurrentPlayerId;
            PlayerSnapshot currentPlayer = snapshot.Players.FirstOrDefault(isCurrentPlayer);
            var record = new GameCheckpointRecord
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
                record.CurrentPlayerName = currentPlayer.Name;
                record.RollsMade = YachtGame.RollsPerTurn - snapshot.RollsLeft;
                record.Dice = CreateDice(snapshot);
            }

            return record;
        }

        private static List<RolledDieRecord> CreateDice(GameSnapshot snapshot)
        {
            var dice = new List<RolledDieRecord>();

            for (int index = 0; index < snapshot.Dice.Count; index++)
            {
                dice.Add(new RolledDieRecord
                {
                    Position = index + FirstDiePosition,
                    Value = snapshot.Dice[index],
                    IsHeld = snapshot.HeldDice[index]
                });
            }

            return dice;
        }

        private static CheckpointPlayerRecord ToPlayerRecord(PlayerSnapshot player)
        {
            Func<ScoreEntry, bool> isFilled = entry => entry.IsFilled;

            return new CheckpointPlayerRecord
            {
                PlayerName = player.Name,
                HasForfeited = player.HasForfeited,
                HasUpperBonus = player.UpperBonus > NoPoints,
                YachtBonusCount = player.YachtBonus / ScoreCard.YachtBonusPoints,
                Scores = player.Scores.Where(isFilled).Select(ToScoreRecord).ToList()
            };
        }

        private static ScoreRecord ToScoreRecord(ScoreEntry entry)
        {
            return new ScoreRecord
            {
                CategoryName = entry.Category.ToString(),
                Points = entry.Points,
                IsUsed = true
            };
        }

        private static GameSnapshot ToSavedGame(GameCheckpointRecord record)
        {
            Enum.TryParse(record.Speed, out GameSpeed speed);
            var game = new GameSnapshot
            {
                RoomCode = record.RoomCode,
                Settings = new RoomSettings
                {
                    MaxPlayers = record.MaxPlayers,
                    IsPrivate = record.IsPrivate,
                    Speed = speed,
                    Name = record.RoomName ?? string.Empty
                },
                RollsLeft = YachtGame.RollsPerTurn - record.RollsMade
            };

            foreach (PlayerSnapshot player in record.Players.Select(ToSavedPlayer))
            {
                game.Players.Add(player);
            }

            foreach (RolledDieRecord die in record.Dice)
            {
                game.Dice.Add(die.Value);
                game.HeldDice.Add(die.IsHeld);
            }

            game.CurrentPlayerId = FindSavedCurrentPlayerId(game, record.CurrentPlayerName);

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

        private static PlayerSnapshot ToSavedPlayer(CheckpointPlayerRecord record)
        {
            var player = new PlayerSnapshot(GameRoom.CreatePlayerId(), record.PlayerName, false)
            {
                HasForfeited = record.HasForfeited,
                YachtBonus = record.YachtBonusCount * ScoreCard.YachtBonusPoints
            };

            foreach (ScoreRecord score in record.Scores)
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
