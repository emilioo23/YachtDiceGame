using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Callbacks;

namespace YachtDice.Server.Services.Game
{
    using Contracts = YachtDice.Server.Contracts.Game;
    using DataExceptions = YachtDice.Server.Data.Exceptions;
    using LogicGame = YachtDice.Server.Logic.Game;
    using LogicLogging = YachtDice.Server.Logic.Logging;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Connects the games with the rest of the server: it applies the actions of the players, tells every
    /// subscribed player what changed and plays the turn of a player who runs
    /// out of time. The room service and the game service share one coordinator. The turn that runs out of
    /// time is played in a thread of the timer, so any error there only goes to the log, because an unhandled
    /// error in that thread would close the whole server. A player who leaves a game in progress has
    /// <see cref="ReconnectSeconds"/> to come back; after that the player is out of the game and loses. A
    /// player who loses the connection has the same time and also loses if another player is still in the
    /// game, so the victory goes to the players who came back. The game is only annulled, and nobody wins,
    /// when nobody else is connected, because then nobody came back to finish it.
    /// </summary>
    public sealed class GameCoordinator
    {
        /// <summary>
        /// Seconds that a player who left a game in progress has to come back before losing.
        /// </summary>
        public const int ReconnectSeconds = 60;

        /// <summary>
        /// Seconds that each player of a game restored after a restart of the server has to come back.
        /// </summary>
        public const int RestartReconnectSeconds = 300;

        private const int RestoreRetrySeconds = 10;

        private readonly LogicGame.IGameManager _gameManager;
        private readonly LogicGame.GameSaver _saver;
        private readonly LogicGame.IGameCheckpointReader _savedGames;

        private readonly CallbackRegistry<Contracts.IGameCallback> _callbacks =
            new CallbackRegistry<Contracts.IGameCallback>(new WcfChannelState<Contracts.IGameCallback>());

        private readonly LogicGame.GameTimers _timers;
        private readonly LogicLogging.AppLogger _logger;
        private LogicGame.TurnClock _restoreClock;

        /// <summary>
        /// Initializes a coordinator without games.
        /// </summary>
        /// <param name="gameManager">The rules and the state of the games.</param>
        /// <param name="saver">Saves the progress and the result of each game.</param>
        /// <param name="savedGames">Reads the games that were in progress when the server stopped.</param>
        public GameCoordinator(
            LogicGame.IGameManager gameManager,
            LogicGame.GameSaver saver,
            LogicGame.IGameCheckpointReader savedGames)
        {
            _gameManager = gameManager
                ?? throw new ArgumentNullException(nameof(gameManager),
                    LogMessages.GameCoordinatorNullDependencyMessage);
            _saver = saver
                ?? throw new ArgumentNullException(nameof(saver), LogMessages.GameCoordinatorNullDependencyMessage);
            _savedGames = savedGames
                ?? throw new ArgumentNullException(nameof(savedGames),
                    LogMessages.GameCoordinatorNullDependencyMessage);
            _timers = new LogicGame.GameTimers(HandleTurnExpired, HandleComputerMove);
            _logger = new LogicLogging.AppLogger(GetType());
        }

        /// <summary>
        /// Raised when a player did not come back in time and lost, so the room can forget the player.
        /// </summary>
        public event Action<LogicRooms.RoomMember> ReconnectTimeExpired;

        /// <summary>
        /// Raised when the game of a room was annulled because a player who lost the connection did not come back
        /// in time and nobody else was connected, so the room can forget every absent player, since nobody can
        /// return to that game.
        /// </summary>
        public event Action<LogicRooms.RoomMember> GameAnnulled;

        /// <summary>
        /// Creates the game of a room that just started and begins to count the first turn.
        /// </summary>
        /// <param name="room">State of the room, with the players who take part in the game.</param>
        public void StartGame(LogicRooms.RoomDetails room)
        {
            List<LogicGame.GameParticipant> participants = room.Players
                .Select(player => new LogicGame.GameParticipant(player.Id, player.DisplayName)
                {
                    IsComputer = player.IsComputer,
                    Difficulty = player.Difficulty
                })
                .ToList();
            LogicGame.GameSnapshot snapshot = _gameManager.Start(room.Code, participants, room.Settings.Speed);

            _saver.Start(room, snapshot);
            _timers.Sync(room.Code, snapshot);
            _logger.Info(string.Format(CultureInfo.InvariantCulture, LogMessages.StartedLogFormat, room.Id));
        }

        /// <summary>
        /// Subscribes a player to the changes of the game and gives the current state.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="callback">Callback channel of the player.</param>
        /// <returns>Whether the player joined and the state of the game.</returns>
        public Contracts.JoinGameResult Join(LogicRooms.RoomMember member, Contracts.IGameCallback callback)
        {
            LogicGame.GameActionResult result = _gameManager.GetState(member);
            var joinResult = new Contracts.JoinGameResult
            {
                Code = Mapping.GameMapper.ToResultCode(result.Status),
                State = Mapping.GameMapper.CreateEmptyState()
            };

            if (result.Status == LogicGame.GameActionStatus.Success)
            {
                _callbacks.Register(member, callback);
                joinResult.State = CreateState(member.RoomCode, result.Snapshot);
            }

            return joinResult;
        }

        /// <summary>
        /// Stops notifying a player, only if the channel that is registered is the given one.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="callback">Callback channel that should be the registered one.</param>
        public void Unsubscribe(LogicRooms.RoomMember member, Contracts.IGameCallback callback)
        {
            _callbacks.RemoveIfCurrent(member, callback);
        }

        /// <summary>
        /// Rolls the dice for a player and tells everyone.
        /// </summary>
        /// <param name="member">Room and identifier of the player who rolls.</param>
        /// <param name="heldDice">One value for each die: true if the die keeps its value.</param>
        /// <returns>Outcome of the roll.</returns>
        public Contracts.GameResultCode Roll(LogicRooms.RoomMember member, IReadOnlyList<bool> heldDice)
        {
            LogicGame.GameActionResult result = _gameManager.Roll(member, heldDice);

            return Complete(member.RoomCode, result, Contracts.GameEventType.DiceRolled);
        }

        /// <summary>
        /// Writes the points of the dice in a box for a player and tells everyone.
        /// </summary>
        /// <param name="member">Room and identifier of the player who chooses the box.</param>
        /// <param name="category">Box to use.</param>
        /// <returns>Outcome of the move.</returns>
        public Contracts.GameResultCode Score(LogicRooms.RoomMember member, Contracts.ScoreCategory category)
        {
            LogicGame.GameActionResult result = _gameManager.Score(member, Mapping.GameMapper.ToLogic(category));

            return CompleteTurn(member.RoomCode, result, Contracts.GameEventType.CategoryScored);
        }

        /// <summary>
        /// Marks that a player left the game on purpose, and tells the others. If the player does not come
        /// back in time, the player loses.
        /// </summary>
        /// <param name="member">Room and identifier of the player who left.</param>
        public void PlayerLeft(LogicRooms.RoomMember member)
        {
            MarkAbsent(member, HandleReconnectExpired);
        }

        /// <summary>
        /// Marks that a player lost the connection, and tells the others. If the player does not come back in
        /// time, the player loses like a player who left, unless nobody else is connected: then the game is
        /// annulled and nobody wins.
        /// </summary>
        /// <param name="member">Room and identifier of the player who lost the connection.</param>
        public void PlayerDisconnected(LogicRooms.RoomMember member)
        {
            MarkAbsent(member, HandleDisconnectExpired);
        }

        /// <summary>
        /// Marks that a player came back to the game, and tells the others.
        /// </summary>
        /// <param name="member">Room and identifier of the player who returned.</param>
        public void PlayerReturned(LogicRooms.RoomMember member)
        {
            _timers.CancelReconnect(member);
            Complete(member.RoomCode, _gameManager.MarkPresent(member), Contracts.GameEventType.PlayerReturned);
        }

        /// <summary>
        /// Removes a player from the game for good, and tells the others.
        /// </summary>
        /// <param name="member">Room and identifier of the player to remove.</param>
        public void PlayerRemoved(LogicRooms.RoomMember member)
        {
            _timers.CancelReconnect(member);
            _callbacks.Remove(member);
            CompleteTurn(member.RoomCode, _gameManager.Remove(member), Contracts.GameEventType.PlayerRemoved);
        }

        /// <summary>
        /// Deletes the game of a room that does not exist anymore.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        public void EndGame(string roomCode)
        {
            _timers.StopRoom(roomCode);
            _gameManager.End(roomCode);
            _saver.End(roomCode);
        }

        /// <summary>
        /// Stops saving the games because the server is closing, so the players who get disconnected while it
        /// closes do not change the saved games, which are restored when the server starts again.
        /// </summary>
        public void KeepGamesForRestart()
        {
            _saver.KeepForRestart();
        }

        /// <summary>
        /// Puts back the games that were in progress when the server stopped. Each player has
        /// <see cref="RestartReconnectSeconds"/> to come back. A player who does not come back loses if another
        /// player came back, and the game is annulled if nobody came back. If the database fails, it tries again
        /// every few seconds until the games can be read.
        /// </summary>
        /// <param name="roomRestorer">The rooms, where the room of each game is put back.</param>
        /// <returns>How many games were restored.</returns>
        /// <exception cref="ArgumentNullException">What puts back the rooms is null.</exception>
        public int RestoreSavedGames(LogicRooms.IRoomRestorer roomRestorer)
        {
            if (roomRestorer == null)
            {
                throw new ArgumentNullException(nameof(roomRestorer), LogMessages.GameCoordinatorNullDependencyMessage);
            }

            var restoredCount = 0;

            try
            {
                foreach (LogicGame.GameSnapshot savedGame in _savedGames.LoadAll())
                {
                    if (roomRestorer.TryRestoreRoom(savedGame, out LogicRooms.RoomDetails room))
                    {
                        _saver.Resume(room);
                        ResumeSavedGame(savedGame);
                        restoredCount++;
                    }
                }

                _logger.Info(string.Format(CultureInfo.InvariantCulture, LogMessages.GamesRestoredLogFormat,
                    restoredCount));
            }
            catch (DataExceptions.DataAccessException ex)
            {
                _logger.Error(ex, LogMessages.GamesNotRestoredLogMessage);
                RetryRestoreLater(roomRestorer);
            }

            return restoredCount;
        }

        private static Contracts.GameEventType ChooseTurnEvent(
            LogicGame.GameSnapshot snapshot,
            Contracts.GameEventType eventType)
        {
            Contracts.GameEventType chosenEventType = eventType;

            if (snapshot.IsAnnulled)
            {
                chosenEventType = Contracts.GameEventType.GameAnnulled;
            }
            else if (snapshot.IsFinished)
            {
                chosenEventType = Contracts.GameEventType.GameFinished;
            }

            return chosenEventType;
        }

        private void MarkAbsent(LogicRooms.RoomMember member, Action<LogicRooms.RoomMember> onExpired)
        {
            _callbacks.Remove(member);

            LogicGame.GameActionResult result = _gameManager.MarkAbsent(member);

            if (result.Status == LogicGame.GameActionStatus.Success
                && !result.Snapshot.IsFinished)
            {
                _timers.StartReconnect(member, ReconnectSeconds, () => onExpired(member));
            }

            CompleteTurn(member.RoomCode, result, Contracts.GameEventType.PlayerDisconnected);
        }

        private Contracts.GameResultCode Complete(
            string roomCode,
            LogicGame.GameActionResult result,
            Contracts.GameEventType eventType)
        {
            if (result.Status == LogicGame.GameActionStatus.Success)
            {
                Publish(roomCode, result.Snapshot, eventType);
            }

            return Mapping.GameMapper.ToResultCode(result.Status);
        }

        private Contracts.GameResultCode CompleteTurn(
            string roomCode,
            LogicGame.GameActionResult result,
            Contracts.GameEventType eventType)
        {
            Contracts.GameEventType chosenEventType = eventType;

            if (result.Status == LogicGame.GameActionStatus.Success)
            {
                chosenEventType = ChooseTurnEvent(result.Snapshot, eventType);
            }

            bool isOver = chosenEventType == Contracts.GameEventType.GameFinished
                || chosenEventType == Contracts.GameEventType.GameAnnulled;

            if (isOver)
            {
                _timers.CancelReconnects(roomCode);
                _saver.SaveResult(roomCode, result.Snapshot);
            }

            return Complete(roomCode, result, chosenEventType);
        }

        private void Publish(string roomCode, LogicGame.GameSnapshot snapshot, Contracts.GameEventType eventType)
        {
            _timers.Sync(roomCode, snapshot);

            Contracts.GameState state = CreateState(roomCode, snapshot);

            NotifyChange(roomCode, state, eventType);
            _saver.SaveProgress(
                roomCode,
                snapshot,
                () => NotifyChange(roomCode, state, Contracts.GameEventType.ProgressNotSaved));
        }

        private void NotifyChange(string roomCode, Contracts.GameState state, Contracts.GameEventType eventType)
        {
            _callbacks.Notify(roomCode, callback => callback.GameChanged(state, eventType));
        }

        private Contracts.GameState CreateState(string roomCode, LogicGame.GameSnapshot snapshot)
        {
            Contracts.GameState state = Mapping.GameMapper.ToContract(snapshot, _timers.GetSecondsLeft(roomCode));

            foreach (Contracts.PlayerScorecard player in state.Players)
            {
                player.ReconnectSecondsLeft =
                    _timers.GetReconnectSecondsLeft(new LogicRooms.RoomMember(roomCode, player.PlayerId));
            }

            return state;
        }

        private void RetryRestoreLater(LogicRooms.IRoomRestorer roomRestorer)
        {
            _restoreClock?.Dispose();
            _restoreClock = new LogicGame.TurnClock(
                LogicGame.TurnClock.NoTurnNumber,
                RestoreRetrySeconds,
                () => RestoreSavedGames(roomRestorer));
        }

        private void ResumeSavedGame(LogicGame.GameSnapshot savedGame)
        {
            Func<LogicGame.PlayerSnapshot, bool> isStillPlaying = player => !player.HasForfeited;

            _gameManager.Restore(savedGame);

            foreach (LogicGame.PlayerSnapshot player in savedGame.Players.Where(isStillPlaying))
            {
                var member = new LogicRooms.RoomMember(savedGame.RoomCode, player.PlayerId);

                _timers.StartReconnect(member, RestartReconnectSeconds, () => HandleDisconnectExpired(member));
            }
        }

        private void HandleReconnectExpired(LogicRooms.RoomMember member)
        {
            _timers.CancelReconnect(member);

            LogicGame.GameActionResult result = _gameManager.Forfeit(member);

            CompleteTurn(member.RoomCode, result, Contracts.GameEventType.PlayerForfeited);

            if (result.Status == LogicGame.GameActionStatus.Success)
            {
                ReconnectTimeExpired?.Invoke(member);
            }
        }

        private void HandleDisconnectExpired(LogicRooms.RoomMember member)
        {
            _timers.CancelReconnect(member);

            if (IsAnyoneElsePresent(member))
            {
                HandleReconnectExpired(member);
            }
            else
            {
                AnnulGame(member);
            }
        }

        private bool IsAnyoneElsePresent(LogicRooms.RoomMember member)
        {
            LogicGame.GameActionResult result = _gameManager.GetState(member);

            return result.Status == LogicGame.GameActionStatus.Success
                && result.Snapshot.IsAnyoneElsePresent(member.PlayerId);
        }

        private void AnnulGame(LogicRooms.RoomMember member)
        {
            LogicGame.GameActionResult result = _gameManager.Annul(member.RoomCode);

            CompleteTurn(member.RoomCode, result, Contracts.GameEventType.PlayerDisconnected);

            if (result.Status == LogicGame.GameActionStatus.Success)
            {
                GameAnnulled?.Invoke(member);
            }
        }

        private void HandleComputerMove(LogicGame.GameTurn turn)
        {
            LogicGame.GameActionResult result = _gameManager.PlayComputerMove(turn);
            bool isSameTurn = result.Status == LogicGame.GameActionStatus.Success
                && result.Snapshot.TurnNumber == turn.TurnNumber;
            Contracts.GameEventType eventType = Contracts.GameEventType.CategoryScored;

            if (isSameTurn)
            {
                eventType = Contracts.GameEventType.DiceRolled;
            }

            CompleteTurn(turn.RoomCode, result, eventType);
        }

        private void HandleTurnExpired(LogicGame.GameTurn turn)
        {
            LogicGame.GameActionResult result = _gameManager.AutoPlay(turn);

            CompleteTurn(turn.RoomCode, result, Contracts.GameEventType.TurnTimedOut);
        }
    }
}
