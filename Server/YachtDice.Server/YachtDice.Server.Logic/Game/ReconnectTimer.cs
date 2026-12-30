using System;
using System.Collections.Generic;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Counts the time that a player who left a game in progress has to come back. When the time is over it
    /// runs the action given at the start. The private steps only run while the lock is held.
    /// </summary>
    internal sealed class ReconnectTimer
    {
        private const int NoSecondsLeft = 0;

        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, Dictionary<string, TurnClock>> _clocksByRoom =
            new Dictionary<string, Dictionary<string, TurnClock>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Starts counting the time of a player. The countdown that the player already had is cancelled.
        /// </summary>
        /// <param name="member">Room and identifier of the player who has to come back.</param>
        /// <param name="seconds">Seconds that the player has.</param>
        /// <param name="onExpired">Action to run if the player does not come back in time.</param>
        public void Start(RoomMember member, int seconds, Action onExpired)
        {
            var clock = new TurnClock(TurnClock.NoTurnNumber, seconds, onExpired);

            lock (_syncRoot)
            {
                DisposeClock(member);

                if (!_clocksByRoom.TryGetValue(member.RoomCode, out Dictionary<string, TurnClock> clocks))
                {
                    clocks = new Dictionary<string, TurnClock>(StringComparer.Ordinal);
                    _clocksByRoom[member.RoomCode] = clocks;
                }

                clocks[member.PlayerId] = clock;
            }
        }

        /// <summary>
        /// Gets the seconds that a player has left to come back.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>The seconds left, or zero if the time of the player is not counted.</returns>
        public int GetSecondsLeft(RoomMember member)
        {
            int secondsLeft = NoSecondsLeft;

            lock (_syncRoot)
            {
                if (HasClock(member))
                {
                    secondsLeft = _clocksByRoom[member.RoomCode][member.PlayerId].SecondsLeft;
                }
            }

            return secondsLeft;
        }

        /// <summary>
        /// Stops counting the time of a player, for example because the player came back.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        public void Cancel(RoomMember member)
        {
            lock (_syncRoot)
            {
                DisposeClock(member);
            }
        }

        /// <summary>
        /// Stops counting the time of every player of a room.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        public void CancelRoom(string roomCode)
        {
            lock (_syncRoot)
            {
                if (_clocksByRoom.TryGetValue(roomCode, out Dictionary<string, TurnClock> clocks))
                {
                    foreach (TurnClock clock in clocks.Values)
                    {
                        clock.Dispose();
                    }

                    _clocksByRoom.Remove(roomCode);
                }
            }
        }

        private bool HasClock(RoomMember member)
        {
            return _clocksByRoom.TryGetValue(member.RoomCode, out Dictionary<string, TurnClock> clocks)
                && clocks.ContainsKey(member.PlayerId);
        }

        private void DisposeClock(RoomMember member)
        {
            if (HasClock(member))
            {
                Dictionary<string, TurnClock> clocks = _clocksByRoom[member.RoomCode];

                clocks[member.PlayerId].Dispose();
                clocks.Remove(member.PlayerId);

                if (clocks.Count == 0)
                {
                    _clocksByRoom.Remove(member.RoomCode);
                }
            }
        }
    }
}
