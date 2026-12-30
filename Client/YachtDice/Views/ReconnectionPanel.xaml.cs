using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Game;
using YachtDice.Client.Logic.Logging;
using YachtDice.GameServiceReference;
using YachtDice.Mapping;
using YachtDice.Navigation;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Notices of the game about the connection: the attempts to recover the connection of the player and the
    /// time left for the players who lost theirs.
    /// </summary>
    public partial class ReconnectionPanel : UserControl
    {
        private const int NoWaitingPlayers = 0;
        private const string NameSeparator = ", ";

        private readonly GameConnectionRecovery _recovery;
        private readonly ConnectionLossHandler _connectionLoss;
        private readonly Func<Task<bool>> _recoverConnection;
        private readonly ReconnectWaitTracker _waitTracker = new ReconnectWaitTracker();

        /// <summary>
        /// Initializes the panel, which recovers the connection of the game from now on.
        /// </summary>
        /// <param name="recovery">Connects the player to the game again.</param>
        /// <param name="connectionLoss">Tells when the connection is lost.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public ReconnectionPanel(GameConnectionRecovery recovery, ConnectionLossHandler connectionLoss)
        {
            InitializeComponent();
            _recovery = recovery
                ?? throw new ArgumentNullException(nameof(recovery), LogMessages.NullDependencyMessage);
            _connectionLoss = connectionLoss
                ?? throw new ArgumentNullException(nameof(connectionLoss), LogMessages.NullDependencyMessage);
            _recoverConnection = RecoverConnectionAsync;
            _recovery.AttemptStarted += HandleAttemptStarted;
            _connectionLoss.UseRecovery(_recoverConnection);
        }

        /// <summary>
        /// Occurs when the recovery of the connection starts or ends.
        /// </summary>
        public event EventHandler ReconnectingChanged;

        /// <summary>
        /// Gets a value indicating whether the connection of the player is being recovered.
        /// </summary>
        public bool IsReconnecting { get; private set; }

        /// <summary>
        /// Stops recovering the connection. The window calls it when it closes.
        /// </summary>
        public void Stop()
        {
            _recovery.AttemptStarted -= HandleAttemptStarted;
            _connectionLoss.ReleaseRecovery(_recoverConnection);
        }

        /// <summary>
        /// Starts or stops the wait for each player who left or came back.
        /// </summary>
        /// <param name="state">State of the game.</param>
        public void UpdateAbsentPlayers(GameState state)
        {
            _waitTracker.Update(GameStateReader.FindAbsentPlayerIds(state));
        }

        /// <summary>
        /// Takes one second from the time of the players who are missing.
        /// </summary>
        public void Tick()
        {
            _waitTracker.Tick();
        }

        /// <summary>
        /// Takes the players who did not come back in time, so that each one is announced once.
        /// </summary>
        /// <returns>Identifiers of those players.</returns>
        public IReadOnlyList<string> TakeExpiredPlayerIds()
        {
            return _waitTracker.TakeExpiredPlayerIds();
        }

        /// <summary>
        /// Shows who is missing and how long the game waits for them.
        /// </summary>
        /// <param name="state">State of the game.</param>
        /// <param name="isFinished">True if the game ended, so it waits for nobody.</param>
        public void ShowWaitingPlayers(GameState state, bool isFinished)
        {
            IReadOnlyList<string> waitingPlayerIds = _waitTracker.GetWaitingPlayerIds();

            if (waitingPlayerIds.Count > NoWaitingPlayers && !isFinished)
            {
                Func<string, string> findName =
                    playerId => GameStateReader.FindPlayerName(state, playerId);
                Func<string, int> findSeconds = _waitTracker.GetSecondsLeft;
                string waitingNames = string.Join(NameSeparator, waitingPlayerIds.Select(findName));
                int secondsLeft = waitingPlayerIds.Min(findSeconds);

                ReconnectTextBlock.Text = string.Format(
                    Strings.Game_Reconnect_WaitingFormat,
                    waitingNames,
                    secondsLeft);
                ReconnectBorder.Visibility = Visibility.Visible;
            }
            else
            {
                ReconnectBorder.Visibility = Visibility.Collapsed;
            }
        }

        private async Task<bool> RecoverConnectionAsync()
        {
            SetReconnecting(true);

            bool isRecovered = await _recovery.RecoverAsync();

            LinkBorder.Visibility = Visibility.Collapsed;
            SetReconnecting(false);

            return isRecovered;
        }

        private void SetReconnecting(bool isReconnecting)
        {
            IsReconnecting = isReconnecting;
            ReconnectingChanged?.Invoke(this, EventArgs.Empty);
        }

        private void HandleAttemptStarted(int attemptNumber)
        {
            LinkTextBlock.Text = string.Format(Strings.Game_Link_ReconnectingFormat, attemptNumber);
            LinkBorder.Visibility = Visibility.Visible;
        }
    }
}
