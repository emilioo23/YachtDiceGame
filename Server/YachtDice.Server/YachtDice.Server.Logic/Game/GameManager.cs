using System;
using System.Collections.Generic;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Keeps the games that are being played and runs each action while it holds a lock, so two players
    /// can never change the same game at the same time.
    /// </summary>
    public sealed class GameManager : IGameManager
    {
        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, YachtGame> _games =
            new Dictionary<string, YachtGame>(StringComparer.OrdinalIgnoreCase);
        private readonly IDieRoller _dieRoller;
        private readonly TurnDuration _turnDuration;

        /// <summary>
        /// Initializes a manager without games.
        /// </summary>
        /// <param name="dieRoller">Rolls the dice of the game.</param>
        /// <param name="turnDuration">Seconds that a turn lasts for each speed of the game.</param>
        public GameManager(IDieRoller dieRoller, TurnDuration turnDuration)
        {
            _dieRoller = dieRoller ?? throw new ArgumentNullException(nameof(dieRoller),
                LogMessages.NullDieRollerMessage);
            _turnDuration = turnDuration
                ?? throw new ArgumentNullException(nameof(turnDuration), LogMessages.NullTurnDurationMessage);
        }

        /// <inheritdoc />
        public GameSnapshot Start(string roomCode, IEnumerable<GameParticipant> participants, GameSpeed speed)
        {
            var game = new YachtGame(participants, _dieRoller, _turnDuration.GetSeconds(speed));

            GameSnapshot snapshot;

            lock (_syncRoot)
            {
                _games[roomCode] = game;
                snapshot = game.CreateSnapshot();
            }

            return snapshot;
        }

        /// <inheritdoc />
        public GameActionResult GetState(RoomMember member)
        {
            return Execute(member.RoomCode, game => CheckMember(game, member.PlayerId));
        }

        /// <inheritdoc />
        public GameActionResult Roll(RoomMember member, IReadOnlyList<bool> heldDice)
        {
            return Execute(member.RoomCode, game => game.Roll(member.PlayerId, heldDice));
        }

        /// <inheritdoc />
        public GameActionResult Score(RoomMember member, ScoreCategory category)
        {
            return Execute(member.RoomCode, game => game.Score(member.PlayerId, category));
        }

        /// <inheritdoc />
        public GameActionResult AutoPlay(GameTurn turn)
        {
            if (turn == null)
            {
                throw new ArgumentNullException(nameof(turn), LogMessages.NullTurnMessage);
            }

            return Execute(turn.RoomCode, game => PlayIfSameTurn(game, turn.TurnNumber, game.AutoPlay));
        }

        /// <inheritdoc />
        public GameActionResult PlayComputerMove(GameTurn turn)
        {
            if (turn == null)
            {
                throw new ArgumentNullException(nameof(turn), LogMessages.NullTurnMessage);
            }

            return Execute(
                turn.RoomCode,
                game => PlayIfSameTurn(game, turn.TurnNumber, game.PlayComputerMove));
        }

        /// <inheritdoc />
        public GameActionResult MarkAbsent(RoomMember member)
        {
            return Execute(member.RoomCode, game => ChangePresence(game, member.PlayerId, false));
        }

        /// <inheritdoc />
        public GameActionResult Forfeit(RoomMember member)
        {
            return Execute(member.RoomCode, game => ForfeitPlayer(game, member.PlayerId));
        }

        /// <inheritdoc />
        public GameActionResult Annul(string roomCode)
        {
            return Execute(roomCode, AnnulGame);
        }

        /// <inheritdoc />
        public GameActionResult MarkPresent(RoomMember member)
        {
            return Execute(member.RoomCode, game => ChangePresence(game, member.PlayerId, true));
        }

        /// <inheritdoc />
        public GameActionResult Remove(RoomMember member)
        {
            return Execute(member.RoomCode, game => RemovePlayer(game, member.PlayerId));
        }

        /// <inheritdoc />
        public GameSnapshot Restore(GameSnapshot savedGame)
        {
            if (savedGame == null)
            {
                throw new ArgumentNullException(nameof(savedGame), LogMessages.NullSavedGameMessage);
            }

            int turnSeconds = _turnDuration.GetSeconds(savedGame.Settings.Speed);
            YachtGame game = YachtGame.Restore(savedGame, _dieRoller, turnSeconds);
            GameSnapshot snapshot;

            lock (_syncRoot)
            {
                _games[savedGame.RoomCode] = game;
                snapshot = game.CreateSnapshot();
            }

            return snapshot;
        }

        /// <inheritdoc />
        public void End(string roomCode)
        {
            lock (_syncRoot)
            {
                _games.Remove(roomCode);
            }
        }

        private static GameActionStatus CheckMember(YachtGame game, string playerId)
        {
            GameActionStatus status;

            if (game.HasPlayer(playerId))
            {
                status = GameActionStatus.Success;
            }
            else
            {
                status = GameActionStatus.PlayerNotInGame;
            }

            return status;
        }

        private static GameActionStatus PlayIfSameTurn(
            YachtGame game,
            int turnNumber,
            Func<GameActionStatus> playTurn)
        {
            GameActionStatus status;

            if (game.TurnNumber == turnNumber)
            {
                status = playTurn();
            }
            else
            {
                status = GameActionStatus.NotYourTurn;
            }

            return status;
        }

        private static GameActionStatus ChangePresence(YachtGame game, string playerId, bool isPresent)
        {
            GameActionStatus status = CheckMember(game, playerId);

            if (status == GameActionStatus.Success && isPresent)
            {
                game.MarkPresent(playerId);
            }
            else if (status == GameActionStatus.Success)
            {
                game.MarkAbsent(playerId);
            }

            return status;
        }

        private static GameActionStatus ForfeitPlayer(YachtGame game, string playerId)
        {
            GameActionStatus status = CheckMember(game, playerId);

            if (status == GameActionStatus.Success)
            {
                game.Forfeit(playerId);
            }

            return status;
        }

        private static GameActionStatus AnnulGame(YachtGame game)
        {
            game.Annul();

            return GameActionStatus.Success;
        }

        private static GameActionStatus RemovePlayer(YachtGame game, string playerId)
        {
            GameActionStatus status = CheckMember(game, playerId);

            if (status == GameActionStatus.Success)
            {
                game.Remove(playerId);
            }

            return status;
        }

        private GameActionResult Execute(string roomCode, Func<YachtGame, GameActionStatus> gameAction)
        {
            GameActionResult result;

            lock (_syncRoot)
            {
                result = RunAction(roomCode, gameAction);
            }

            return result;
        }

        private GameActionResult RunAction(string roomCode, Func<YachtGame, GameActionStatus> gameAction)
        {
            GameActionResult result;

            if (_games.TryGetValue(roomCode, out YachtGame game))
            {
                GameActionStatus status = gameAction(game);

                if (status == GameActionStatus.Success)
                {
                    result = GameActionResult.CreateSucceeded(game.CreateSnapshot());
                }
                else
                {
                    result = GameActionResult.CreateFailed(status);
                }
            }
            else
            {
                result = GameActionResult.CreateFailed(GameActionStatus.GameNotFound);
            }

            return result;
        }
    }
}
