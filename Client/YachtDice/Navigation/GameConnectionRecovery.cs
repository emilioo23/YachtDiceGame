using System;
using System.Diagnostics;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Connection;
using YachtDice.Client.Logic.Logging;
using YachtDice.GameServiceReference;
using YachtDice.Gateway;
using YachtDice.RoomServiceReference;
using YachtDice.Utils;

namespace YachtDice.Navigation
{
    /// <summary>
    /// Gets back the connections of a player to a match in progress when the network fails. The server keeps
    /// the player as absent for a while, so it is enough to connect again with the same room and the same
    /// player: the server gives back the place in the match. The attempts stop when the server stops waiting.
    /// </summary>
    public sealed class GameConnectionRecovery
    {
        private const int MillisecondsPerSecond = 1000;

        private readonly RoomGateway _roomGateway;
        private readonly ChatGateway _chat;
        private readonly GameGateway _gameGateway;
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private readonly AppLogger _logger;

        /// <summary>
        /// Initializes the recovery of the connections of a player to a match.
        /// </summary>
        /// <param name="roomGateway">Connection of the player to the room.</param>
        /// <param name="chat">Connection of the player to the chat of the room.</param>
        /// <param name="gameGateway">Connection of the player to the game of the room.</param>
        /// <exception cref="ArgumentNullException">Any of the connections is null.</exception>
        public GameConnectionRecovery(RoomGateway roomGateway, ChatGateway chat, GameGateway gameGateway)
        {
            _roomGateway = roomGateway ?? throw new ArgumentNullException(nameof(roomGateway),
                LogMessages.NullGatewayMessage);
            _chat = chat ?? throw new ArgumentNullException(nameof(chat), LogMessages.NullGatewayMessage);
            _gameGateway = gameGateway ?? throw new ArgumentNullException(nameof(gameGateway),
                LogMessages.NullGatewayMessage);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Event triggered when a new attempt to reconnect starts, with the number of the attempt.
        /// </summary>
        public event Action<int> AttemptStarted;

        /// <summary>
        /// Event triggered when the player is connected again, with the state of the match that the server has.
        /// </summary>
        public event Action<GameState> Restored;

        /// <summary>
        /// Tries to connect the player again to the match until it works or the server stops waiting.
        /// </summary>
        /// <returns>True if the player is back in the match; false if the time ran out.</returns>
        public async Task<bool> RecoverAsync()
        {
            var loop = new ReconnectLoop(TryRestoreAsync, WaitAsync, GetElapsedSeconds);
            loop.AttemptStarted += HandleAttemptStarted;
            _stopwatch.Restart();

            bool isRestored = await loop.RunAsync();

            return isRestored;
        }

        private static Task WaitAsync(int seconds)
        {
            return Task.Delay(seconds * MillisecondsPerSecond);
        }

        private int GetElapsedSeconds()
        {
            return (int)_stopwatch.Elapsed.TotalSeconds;
        }

        private void HandleAttemptStarted(int attemptNumber)
        {
            AttemptStarted?.Invoke(attemptNumber);
        }

        private async Task<ReconnectAttemptResult> TryRestoreAsync()
        {
            ReconnectAttemptResult result = ReconnectAttemptResult.Failed;

            AbandonConnections();

            try
            {
                result = await ConnectAgainAsync();

                if (result == ReconnectAttemptResult.Restored)
                {
                    _logger.Info(LogMessages.RestoredLogMessage);
                }
            }
            catch (GatewayException ex) when (ex.ErrorCode == GatewayErrorCode.SessionExpired)
            {
                _logger.Warning(ex, LogMessages.SessionEndedLogMessage);
                result = ReconnectAttemptResult.SessionEnded;
            }
            catch (GatewayException ex)
            {
                _logger.Warning(ex, LogMessages.AttemptFailedLogMessage);
            }

            return result;
        }

        private void AbandonConnections()
        {
            _gameGateway.Abandon();
            _chat.Abandon();
            _roomGateway.Abandon();
        }

        private async Task<ReconnectAttemptResult> ConnectAgainAsync()
        {
            ReconnectAttemptResult result = ReconnectAttemptResult.Failed;

            await _roomGateway.Session.Presence.ConnectAsync(
                _roomGateway.Session.DisplayName,
                _roomGateway.Session.SessionToken);
            RoomResultCode roomResult = await _roomGateway.JoinRoomAsync(_roomGateway.CurrentRoom.Code);

            if (roomResult == RoomResultCode.Success)
            {
                await _chat.TryJoinAsync();

                if (await JoinGameAsync())
                {
                    result = ReconnectAttemptResult.Restored;
                }
            }
            else
            {
                _logger.Warning(LogMessages.RoomRefusedLogMessage);
                result = roomResult == RoomResultCode.RoomNotFound
                    ? ReconnectAttemptResult.SessionEnded
                    : ReconnectAttemptResult.Failed;
            }

            return result;
        }

        private async Task<bool> JoinGameAsync()
        {
            JoinGameResult result = await _gameGateway.JoinAsync();
            bool isJoined = result.Code == GameResultCode.Success;

            if (isJoined)
            {
                Restored?.Invoke(result.State);
            }
            else
            {
                _logger.Warning(LogMessages.GameRefusedLogMessage);
            }

            return isJoined;
        }
    }
}
