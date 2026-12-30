using System;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Counts every time that the games need: the turn of each player, the wait before each move of a computer
    /// player and the time that an absent player has to come back.
    /// </summary>
    public sealed class GameTimers
    {
        private const int ComputerMoveSeconds = 2;

        private readonly TurnTimer _turnTimer;
        private readonly TurnTimer _computerTimer;
        private readonly ReconnectTimer _reconnectTimer = new ReconnectTimer();

        /// <summary>
        /// Initializes the timers without anything to count.
        /// </summary>
        /// <param name="onTurnExpired">Action to run when a player runs out of time in a turn.</param>
        /// <param name="onComputerMove">Action to run when a computer player has to move.</param>
        /// <exception cref="ArgumentNullException">Any of the actions is null.</exception>
        public GameTimers(Action<GameTurn> onTurnExpired, Action<GameTurn> onComputerMove)
        {
            _turnTimer = new TurnTimer(onTurnExpired);
            _computerTimer = new TurnTimer(onComputerMove);
        }

        /// <summary>
        /// Makes the timers of a room count the current turn of its game. A turn that is already being counted
        /// goes on, and a game without a current turn stops counting.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="snapshot">Current state of the game.</param>
        public void Sync(string roomCode, GameSnapshot snapshot)
        {
            bool hasTurn = !snapshot.IsFinished
                && !string.IsNullOrEmpty(snapshot.CurrentPlayerId);
            var turn = new GameTurn(roomCode, snapshot.TurnNumber);

            if (!hasTurn)
            {
                _turnTimer.Stop(roomCode);
            }
            else if (!_turnTimer.IsCounting(turn))
            {
                _turnTimer.Start(turn, snapshot.TurnSeconds);
            }

            SyncComputerTimer(turn, hasTurn && snapshot.IsComputerTurn);
        }

        /// <summary>
        /// Gets the seconds that the current turn of a room has left.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>The seconds left, or zero if no turn is counted.</returns>
        public int GetSecondsLeft(string roomCode)
        {
            return _turnTimer.GetSecondsLeft(roomCode);
        }

        /// <summary>
        /// Starts counting the time that an absent player has to come back.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="seconds">Seconds that the player has.</param>
        /// <param name="onExpired">Action to run if the player does not come back in time.</param>
        public void StartReconnect(RoomMember member, int seconds, Action onExpired)
        {
            _reconnectTimer.Start(member, seconds, onExpired);
        }

        /// <summary>
        /// Gets the seconds that an absent player has left to come back.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>The seconds left, or zero if the player is not absent.</returns>
        public int GetReconnectSecondsLeft(RoomMember member)
        {
            return _reconnectTimer.GetSecondsLeft(member);
        }

        /// <summary>
        /// Stops counting the time of an absent player, for example because the player came back.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        public void CancelReconnect(RoomMember member)
        {
            _reconnectTimer.Cancel(member);
        }

        /// <summary>
        /// Stops counting the time of every absent player of a room, because its game is over.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        public void CancelReconnects(string roomCode)
        {
            _reconnectTimer.CancelRoom(roomCode);
        }

        /// <summary>
        /// Stops counting every time of a room.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        public void StopRoom(string roomCode)
        {
            _turnTimer.Stop(roomCode);
            _computerTimer.Stop(roomCode);
            _reconnectTimer.CancelRoom(roomCode);
        }

        private void SyncComputerTimer(GameTurn turn, bool isComputerTurn)
        {
            if (isComputerTurn)
            {
                _computerTimer.Start(turn, ComputerMoveSeconds);
            }
            else
            {
                _computerTimer.Stop(turn.RoomCode);
            }
        }
    }
}
