using System.Threading;
using Xunit;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Services;

namespace YachtDice.Server.Tests.Game
{
    /// <summary>
    /// Times that the server counts for the game of a room.
    /// </summary>
    public class GameTimersTests
    {
        private const string RoomCode = "ROOM01";
        private const string PlayerId = "player-1";
        private const int TurnNumber = 3;
        private const int TurnSeconds = 60;
        private const int NoSeconds = 0;
        private const int OneSecond = 1;
        private const int LongWaitMilliseconds = 5000;
        private const int CancelledWaitMilliseconds = 1300;

        private readonly ManualResetEventSlim _turnExpired = new ManualResetEventSlim();
        private readonly ManualResetEventSlim _computerMoved = new ManualResetEventSlim();
        private readonly ManualResetEventSlim _reconnectExpired = new ManualResetEventSlim();
        private readonly RoomMember _member = new RoomMember(RoomCode, PlayerId);
        private readonly GameTimers _timers;

        /// <summary>
        /// Prepares the timers with actions that only record that they ran.
        /// </summary>
        public GameTimersTests()
        {
            _timers = new GameTimers(turn => _turnExpired.Set(), turn => _computerMoved.Set());
        }

        [Fact]
        public void Sync_GameWithATurn_CountsTheTurn()
        {
            _timers.Sync(RoomCode, CreateSnapshot(TurnSeconds));

            int secondsLeft = _timers.GetSecondsLeft(RoomCode);

            Assert.InRange(secondsLeft, OneSecond, TurnSeconds);
        }

        [Fact]
        public void Sync_TurnWithoutTimeLeft_RunsTheTurnAction()
        {
            _timers.Sync(RoomCode, CreateSnapshot(NoSeconds));

            Assert.True(_turnExpired.Wait(LongWaitMilliseconds));
        }

        [Fact]
        public void Sync_TurnOfAComputerPlayer_RunsTheComputerAction()
        {
            GameSnapshot snapshot = CreateSnapshot(TurnSeconds);
            snapshot.IsComputerTurn = true;

            _timers.Sync(RoomCode, snapshot);

            Assert.True(_computerMoved.Wait(LongWaitMilliseconds));
        }

        [Fact]
        public void Sync_FinishedGame_StopsTheTurn()
        {
            GameSnapshot finished = CreateSnapshot(TurnSeconds);
            finished.IsFinished = true;
            _timers.Sync(RoomCode, CreateSnapshot(TurnSeconds));

            _timers.Sync(RoomCode, finished);

            Assert.Equal(NoSeconds, _timers.GetSecondsLeft(RoomCode));
        }

        [Fact]
        public void StopRoom_TurnInProgress_StopsTheTurn()
        {
            _timers.Sync(RoomCode, CreateSnapshot(TurnSeconds));

            _timers.StopRoom(RoomCode);

            Assert.Equal(NoSeconds, _timers.GetSecondsLeft(RoomCode));
        }

        [Fact]
        public void StartReconnect_PlayerDoesNotReturn_RunsTheAction()
        {
            _timers.StartReconnect(_member, NoSeconds, () => _reconnectExpired.Set());

            Assert.True(_reconnectExpired.Wait(LongWaitMilliseconds));
        }

        [Fact]
        public void CancelReconnect_PlayerReturned_DoesNotRunTheAction()
        {
            _timers.StartReconnect(_member, OneSecond, () => _reconnectExpired.Set());

            _timers.CancelReconnect(_member);

            Assert.False(_reconnectExpired.Wait(CancelledWaitMilliseconds));
        }

        private static GameSnapshot CreateSnapshot(int turnSeconds)
        {
            return new GameSnapshot
            {
                CurrentPlayerId = PlayerId,
                TurnNumber = TurnNumber,
                TurnSeconds = turnSeconds
            };
        }
    }
}
