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

        /// <summary>
        /// Starts the game of a room. If the room already had a game, the new one replaces it.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="participants">Players of the game, in the order of the turns.</param>
        /// <param name="speed">Speed chosen for the game, which sets the time of each turn.</param>
        /// <returns>The state of the new game.</returns>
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

        /// <summary>
        /// Gets the state of the game of a room for a player who takes part in it.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        public GameActionResult GetState(RoomMember member)
        {
            return Execute(member.RoomCode, game => CheckMember(game, member.PlayerId));
        }

        /// <summary>
        /// Rolls the dice for the player whose turn it is.
        /// </summary>
        /// <param name="member">Room and identifier of the player who rolls.</param>
        /// <param name="heldDice">One value for each die: true if the die keeps its value.</param>
        /// <returns>The state of the game after the roll, or the reason why it was rejected.</returns>
        public GameActionResult Roll(RoomMember member, IReadOnlyList<bool> heldDice)
        {
            return Execute(member.RoomCode, game => game.Roll(member.PlayerId, heldDice));
        }

        /// <summary>
        /// Writes the points of the current dice in a box and passes the turn.
        /// </summary>
        /// <param name="member">Room and identifier of the player who chooses the box.</param>
        /// <param name="category">Box to use.</param>
        /// <returns>The state of the game after the move, or the reason why it was rejected.</returns>
        public GameActionResult Score(RoomMember member, ScoreCategory category)
        {
            return Execute(member.RoomCode, game => game.Score(member.PlayerId, category));
        }

        /// <summary>
        /// Plays the turn of the current player because the time is over. Nothing happens if the turn
        /// already changed, which means that the player played in time.
        /// </summary>
        /// <param name="turn">Turn that ran out of time, with the code of its room and its number.</param>
        /// <returns>The state of the game after the move, or the reason why nothing was done.</returns>
        /// <exception cref="ArgumentNullException">The turn is null.</exception>
        public GameActionResult AutoPlay(GameTurn turn)
        {
            if (turn == null)
            {
                throw new ArgumentNullException(nameof(turn), LogMessages.NullTurnMessage);
            }

            return Execute(turn.RoomCode, game => PlayIfSameTurn(game, turn.TurnNumber, game.AutoPlay));
        }

        /// <summary>
        /// Plays one move of the computer player whose turn it is, if the turn did not change meanwhile.
        /// </summary>
        /// <param name="turn">Room and number of the turn of the computer player.</param>
        /// <returns>The state after the move, or the reason why the move was not played.</returns>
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

        /// <summary>
        /// Marks that a player is not connected to the game. If the player already rolled in this turn, the dice are
        /// written in the best box.
        /// </summary>
        /// <param name="member">Room and identifier of the player who left.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        public GameActionResult MarkAbsent(RoomMember member)
        {
            return Execute(member.RoomCode, game => ChangePresence(game, member.PlayerId, false));
        }

        /// <summary>
        /// Takes an absent player out of the game for good because the player did not come back in time. The
        /// player loses. If only one player is left, the game finishes and that player wins.
        /// </summary>
        /// <param name="member">Room and identifier of the player who did not return.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        public GameActionResult Forfeit(RoomMember member)
        {
            return Execute(member.RoomCode, game => ForfeitPlayer(game, member.PlayerId));
        }

        /// <summary>
        /// Cancels the game of a room because a player lost the connection and did not come back in time, and
        /// nobody else is connected. Nobody wins. If the game already ended, it stays as it was.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        public GameActionResult Annul(string roomCode)
        {
            return Execute(roomCode, AnnulGame);
        }

        /// <summary>
        /// Marks that a player came back to the game.
        /// </summary>
        /// <param name="member">Room and identifier of the player who returned.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        public GameActionResult MarkPresent(RoomMember member)
        {
            return Execute(member.RoomCode, game => ChangePresence(game, member.PlayerId, true));
        }

        /// <summary>
        /// Removes a player from the game for good, for example because the host kicked the player.
        /// </summary>
        /// <param name="member">Room and identifier of the player to remove.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        public GameActionResult Remove(RoomMember member)
        {
            return Execute(member.RoomCode, game => RemovePlayer(game, member.PlayerId));
        }

        /// <summary>
        /// Puts back a game that was saved before the server stopped. Every player starts absent.
        /// </summary>
        /// <param name="savedGame">Saved game, with the identifiers that the room gave to the players.</param>
        /// <returns>The state of the restored game.</returns>
        /// <exception cref="ArgumentNullException">The saved game is null.</exception>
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

        /// <summary>
        /// Deletes the game of a room, for example because the room was closed.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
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
