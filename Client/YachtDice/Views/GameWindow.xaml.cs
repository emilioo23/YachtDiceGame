using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using YachtDice.Actions;
using YachtDice.Audio;
using YachtDice.Client.Logic.Game;
using YachtDice.Client.Logic.Logging;
using YachtDice.Composition;
using YachtDice.GameServiceReference;
using YachtDice.Gateway;
using YachtDice.Mapping;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.Resources;
using YachtDice.RoomServiceReference;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Window where the match is played: dice, scorecard and chat. The server decides everything about the
    /// game, so the window only shows the state that the server sends and asks for the moves of the player.
    /// </summary>
    public partial class GameWindow : Window
    {
        private const int NoRolls = 0;
        private const int NoText = 0;
        private const int ClockIntervalSeconds = 1;
        private const double TurnPulseScale = 1.15;
        private const int TurnPulseMilliseconds = 400;

        private readonly string _playerId;
        private readonly RoomGateway _roomGateway;
        private readonly ChatGateway _chat;
        private readonly ChatSession _chatSession;
        private readonly ClientServices _services;
        private readonly GameGateway _gameGateway;
        private readonly MatchPlayersPanel _playersPanel;
        private readonly DiceBoard _diceBoard;
        private readonly ScorecardGrid _scorecard;
        private readonly GameActions _actions;
        private readonly MatchAnnouncer _announcer;
        private readonly RoomPresenceAnnouncer _presence;
        private readonly ReconnectionPanel _reconnectionPanel;
        private readonly HeldDiceSelection _heldDice = new HeldDiceSelection();
        private readonly StateVersionGate _versionGate = new StateVersionGate();
        private readonly TurnCountdown _countdown = new TurnCountdown();
        private readonly SoundEffectPlayer _sounds;
        private readonly ElementAnimator _animator = new ElementAnimator();
        private readonly DispatcherTimer _clock = new DispatcherTimer();
        private readonly GameConnectionRecovery _connectionRecovery;
        private readonly AppLogger _logger = new AppLogger(typeof(GameWindow));

        private bool _isLeavingOnClose = true;
        private bool _isReturningToLogin;
        private bool _isClosed;
        private bool _isCloseAllowed;
        private bool _isAskingToClose;
        private bool _isBusy;
        private List<GamePlayer> _gamePlayers;
        private GameState _state;

        /// <summary>
        /// Initializes the game window of a room whose game has just started.
        /// </summary>
        /// <param name="roomGateway">Connection of the player to the room.</param>
        /// <param name="chat">Connection of the player to the chat of the room and whether it is available.</param>
        /// <param name="gameGateway">Connection of the player to the game of the room, not started yet.</param>
        public GameWindow(RoomGateway roomGateway, ChatGateway chat, GameGateway gameGateway)
        {
            _roomGateway = roomGateway ?? throw new ArgumentNullException(nameof(roomGateway),
                LogMessages.NullRoomGatewayMessage);
            _chat = chat ?? throw new ArgumentNullException(nameof(chat), LogMessages.NullChatMessage);
            _gameGateway = gameGateway ?? throw new ArgumentNullException(nameof(gameGateway),
                LogMessages.NullGatewayMessage);
            _services = _roomGateway.Session.Services;
            _sounds = new SoundEffectPlayer(_services.Audio);
            InitializeComponent();
            _playerId = roomGateway.PlayerId;
            _chatSession = new ChatSession(chat, _playerId);
            _connectionRecovery = new GameConnectionRecovery(roomGateway, chat, _gameGateway);
            _reconnectionPanel = new ReconnectionPanel(_connectionRecovery, _services.ConnectionLoss);
            _actions = new GameActions(_gameGateway);
            _diceBoard = new DiceBoard(DiceCanvas, this);
            _scorecard = new ScorecardGrid(CategoriesPanel, this, _services.Gameplay);
            _announcer = new MatchAnnouncer(ChatPanelControl, _sounds, new YachtCelebration(CelebrationCanvas, this));
            _presence = new RoomPresenceAnnouncer(ChatPanelControl, roomGateway.CurrentRoom);
            _playersPanel = _services.Windows.CreatePanel<MatchPlayersPanel>(_roomGateway.Session);

            ShowPanels();
            ShowRoom(roomGateway.CurrentRoom);
            ConnectGame();
            StartChat();
            Closing += HandleWindowClosing;
            Closed += HandleWindowClosed;
        }

        private TurnPhase CurrentPhase => TurnPhaseResolver.ResolvePhase(
            _state.Status == GameStatus.Finished,
            _state.CurrentPlayerId,
            _playerId);

        private bool IsLocalTurn => _state != null && CurrentPhase == TurnPhase.LocalTurn;

        private bool CanAct => IsLocalTurn && !_isBusy && !_reconnectionPanel.IsReconnecting;

        private bool CanRoll => CanAct && _state.RollsLeft > NoRolls;

        private bool CanHold => CanRoll && _state.RollsLeft < TurnTexts.MaxRolls;

        private void ShowPanels()
        {
            ReconnectionHost.Content = _reconnectionPanel;
            PlayersHost.Content = _playersPanel;
            SettingsPanel.Show(_services.Audio, _services.Gameplay);
            SettingsPanel.PotentialPointsChanged += HandlePotentialPointsChanged;
            _diceBoard.DieClicked += HandleDieClick;
        }

        private void ShowRoom(RoomState room)
        {
            _gamePlayers = GamePlayerFactory.CreateForRoom(room, _playerId);
            GamePlayersItemsControl.ItemsSource = _gamePlayers;
            _playersPanel.ShowPlayers(_gamePlayers);
            RoomCodeTextBlock.Text = string.Format(Strings.Lobby_RoomCodeFormat, room.Code);
            ApplyHostControls(room);
            LanguageSwitcherControl.ReopenWindowFunc = ReopenWindow;
        }

        private void ConnectGame()
        {
            _roomGateway.RoomChanged += HandleRoomChanged;
            _gameGateway.GameChanged += HandleGameChanged;
            _services.ConnectionLoss.Watch(_gameGateway);
            _connectionRecovery.Restored += HandleConnectionRestored;
            _reconnectionPanel.ReconnectingChanged += HandleReconnectingChanged;
            _services.ConnectionLoss.ReturningToLogin += HandleReturnToLogin;
            _clock.Interval = TimeSpan.FromSeconds(ClockIntervalSeconds);
            _clock.Tick += HandleClockTick;
            RollButton.IsEnabled = false;
            _services.Music.Play(MusicTrack.GameTheme);
            Loaded += HandleWindowLoaded;
        }

        private void HandleReturnToLogin()
        {
            _isCloseAllowed = true;
            _isReturningToLogin = true;
        }

        private void SwitchTo(Window nextWindow)
        {
            _isCloseAllowed = true;
            WindowNavigator.SwitchTo(this, nextWindow);
        }

        private void RememberFinishedMatch()
        {
            _roomGateway.Session.LastOfferedMatchCode = _roomGateway.CurrentRoom.Code;
        }

        private Window ReopenWindow()
        {
            _isLeavingOnClose = false;
            _isCloseAllowed = true;

            GameWindow window = LobbyNavigator.CreateGameWindow(_roomGateway, _chat);
            window.ContinueTurn(_state, _heldDice);

            return window;
        }

        private void ContinueTurn(GameState state, HeldDiceSelection savedHeldDice)
        {
            bool[] heldDice = savedHeldDice.ToArray();

            _state = state;

            for (int dieIndex = 0; dieIndex < heldDice.Length; dieIndex++)
            {
                _heldDice.Toggle(dieIndex, heldDice[dieIndex]);
            }
        }

        private void StartChat()
        {
            ChatPanelControl.ShowNotice(Strings.Game_Chat_MatchStartedMessage);
            _chatSession.Attach(ChatPanelControl);
        }

        private async void HandleWindowLoaded(object sender, RoutedEventArgs e)
        {
            string errorMessage = await JoinGameAsync();

            if (!_isClosed)
            {
                ContinueAfterJoin(errorMessage);
            }
        }

        private void ContinueAfterJoin(string errorMessage)
        {
            if (errorMessage.Length > NoText)
            {
                CustomDialogWindow.ShowMessage(this, errorMessage);
                SwitchTo(_services.Windows.CreateMenu(_roomGateway.Session));
            }
            else
            {
                _clock.Start();
            }
        }

        private async Task<string> JoinGameAsync()
        {
            string errorMessage = string.Empty;

            try
            {
                JoinGameResult result = await _gameGateway.JoinAsync();

                if (result.Code == GameResultCode.Success)
                {
                    AcceptState(result.State);
                }
                else
                {
                    errorMessage = GameResultMessages.GetMessage(result.Code);
                }
            }
            catch (GatewayException ex)
            {
                errorMessage = GatewayErrorMessages.GetMessage(ex.ErrorCode);
            }

            return errorMessage;
        }

        private void HandleGameChanged(GameState state, GameEventType eventType)
        {
            Dispatcher.BeginInvoke(new Action(() => ApplyChange(state, eventType)));
        }

        private void ApplyChange(GameState state, GameEventType eventType)
        {
            if (!_isClosed && eventType == GameEventType.GameAnnulled)
            {
                LeaveBecauseAnnulled();
            }
            else if (!_isClosed && eventType == GameEventType.ProgressNotSaved)
            {
                ChatPanelControl.ShowNotice(Strings.Game_ProgressNotSaved);
            }
            else if (!_isClosed && _versionGate.TryAccept(state.Version))
            {
                AnnounceEvent(state, eventType);
                ShowState(state);
            }
        }

        private void AcceptState(GameState state)
        {
            if (!_isClosed && _versionGate.TryAccept(state.Version))
            {
                ShowState(state);
            }
        }

        private void ShowState(GameState state)
        {
            bool isNewTurn = _state == null || _state.TurnNumber != state.TurnNumber;
            bool isNewRoll = !isNewTurn && state.RollsLeft < _state.RollsLeft;

            _state = state;

            if (isNewTurn)
            {
                _heldDice.Clear();
            }

            _countdown.Reset(state.TurnSecondsLeft);
            _reconnectionPanel.UpdateAbsentPlayers(state);
            RenderState();

            if (isNewRoll)
            {
                _diceBoard.Roll(_state.Dice, IsDieHeld);
            }

            if (isNewTurn && IsLocalTurn)
            {
                AnnounceLocalTurn();
            }

            if (CurrentPhase == TurnPhase.Finished)
            {
                GoToResultsWindow();
            }
        }

        private void AnnounceLocalTurn()
        {
            _sounds.Play(SoundEffect.YourTurn);
            _animator.Pulse(TurnTextBlock, TurnPulseScale, TimeSpan.FromMilliseconds(TurnPulseMilliseconds));
            TaskbarAlert.FlashIfInactive(this);
        }

        private void RenderState()
        {
            TurnTextBlock.Text = TurnTexts.GetTurnText(_state, CurrentPhase);
            HintTextBlock.Text = TurnTexts.GetHintText(_state, CurrentPhase);
            RoundInfoTextBlock.Text = string.Format(
                Strings.Game_Topbar_RoundInfo,
                _state.Round,
                Enum.GetValues(typeof(ScoreCategory)).Length);

            RenderTimer();
            _reconnectionPanel.ShowWaitingPlayers(_state, CurrentPhase == TurnPhase.Finished);
            RenderDice();
            _scorecard.Render(_state, _gamePlayers, HandleCategoryClickAsync);
            RenderRollButton();
        }

        private void RenderTimer()
        {
            bool isRunning = CurrentPhase == TurnPhase.LocalTurn || CurrentPhase == TurnPhase.OpponentTurn;

            if (isRunning)
            {
                TimerTextBlock.Text = string.Format(Strings.Game_Timer_SecondsLeft, _countdown.SecondsLeft);
            }
            else
            {
                TimerTextBlock.Text = string.Empty;
            }
        }

        private void HandleClockTick(object sender, EventArgs e)
        {
            if (_state != null)
            {
                _countdown.Tick();
                _reconnectionPanel.Tick();
                RenderTimer();
                _reconnectionPanel.ShowWaitingPlayers(_state, CurrentPhase == TurnPhase.Finished);
            }
        }

        private void HandleConnectionRestored(GameState state)
        {
            if (!_isClosed)
            {
                AcceptState(state);
                ChatPanelControl.ShowNotice(Strings.Game_Chat_ConnectionRestored);
            }
        }

        private void RenderDice()
        {
            _diceBoard.Render(_state.Dice, IsDieHeld);
        }

        private bool IsDieHeld(int dieIndex)
        {
            bool isHeld = dieIndex < _state.HeldDice.Length && _state.HeldDice[dieIndex];

            if (IsLocalTurn)
            {
                isHeld = _heldDice.IsHeld(dieIndex);
            }

            return isHeld;
        }

        private void RenderRollButton()
        {
            RollButton.Content = string.Format(Strings.Game_Dice_ButtonRoll, TurnTexts.MaxRolls - _state.RollsLeft);
            RollButton.IsEnabled = CanRoll;
        }

        private void HandleDieClick(int dieIndex)
        {
            if (_state != null && _heldDice.Toggle(dieIndex, CanHold))
            {
                RenderDice();
            }
        }

        private void GameWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool isTyping = Keyboard.FocusedElement is TextBoxBase;

            if (!isTyping)
            {
                HandleShortcut(e);
            }
        }

        private void HandleShortcut(KeyEventArgs e)
        {
            if (e.Key == Key.Space && RollButton.IsEnabled)
            {
                RollButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                e.Handled = true;
            }
            else if (GameKeyboard.TryGetDieIndex(e.Key, out int dieIndex))
            {
                HandleDieClick(dieIndex);
                e.Handled = true;
            }
        }

        private async void RollButton_Click(object sender, RoutedEventArgs e)
        {
            await RunActionAsync(() => _actions.RollDiceAsync(_heldDice.ToArray()));
        }

        private async Task HandleCategoryClickAsync(ScoreCategory category)
        {
            if (IsLocalTurn)
            {
                await RunActionAsync(() => _actions.SelectCategoryAsync(category));
            }
        }

        private async Task RunActionAsync(Func<Task<string>> gameAction)
        {
            if (!_isBusy && !_reconnectionPanel.IsReconnecting)
            {
                _isBusy = true;
                RollButton.IsEnabled = false;
                LanguageSwitcherControl.IsEnabled = false;

                string errorMessage = await gameAction();

                _isBusy = false;

                if (!_isClosed)
                {
                    LanguageSwitcherControl.IsEnabled = !_reconnectionPanel.IsReconnecting;
                    RenderRollButton();
                    ShowActionError(errorMessage);
                }
            }
        }

        private void ShowActionError(string errorMessage)
        {
            if (errorMessage.Length > NoText)
            {
                CustomDialogWindow.ShowMessage(this, errorMessage);
            }
        }

        private void AnnounceEvent(GameState state, GameEventType eventType)
        {
            if (_state != null)
            {
                _announcer.Announce(_state, state, eventType);
            }

            if (_state != null && eventType == GameEventType.PlayerForfeited)
            {
                _announcer.AnnounceForfeits(_state, _reconnectionPanel.TakeExpiredPlayerIds());
            }
        }

        private void GoToResultsWindow()
        {
            List<FinalPlace> finalPlaces = FinalPlaceFactory.Create(_state, _gamePlayers);

            if (!_roomGateway.Session.IsGuest)
            {
                TellIfResultWasSaved();
            }

            _sounds.Play(SoundEffect.GameOver);
            RememberFinishedMatch();
            SwitchTo(_services.Windows.Create<ResultsWindow, PlayerSession, MatchOutcome>(
                _roomGateway.Session,
                new MatchOutcome(StandingsBuilder.Build(finalPlaces), _playerId)));
        }

        private void TellIfResultWasSaved()
        {
            if (_state.HasResultSaveFailed)
            {
                _services.ConnectionLoss.Situation = ConnectionLossSituation.ResultNotSaved;
                CustomDialogWindow.ShowMessage(this, Strings.Game_ResultNotSaved);
            }
            else
            {
                _services.ConnectionLoss.Situation = ConnectionLossSituation.ResultSaved;
            }
        }

        private void HandleRoomChanged(RoomState room, RoomEventType eventType)
        {
            Dispatcher.BeginInvoke(new Action(() => ApplyRoomChange(room, eventType)));
        }

        private void ApplyRoomChange(RoomState room, RoomEventType eventType)
        {
            if (!_isClosed)
            {
                ShowRoomChange(room, eventType);
            }
        }

        private void ShowRoomChange(RoomState room, RoomEventType eventType)
        {
            if (eventType == RoomEventType.PlayerKicked && !IsInside(room))
            {
                LeaveBecauseKicked();
            }
            else
            {
                _presence.Announce(room, eventType);
                ShowRoomPlayers(room);
                ApplyHostControls(room);
            }
        }

        private bool IsInside(RoomState room)
        {
            Func<RoomPlayer, bool> isSameId = player => player.Id == _playerId;

            return room.Players.Any(isSameId);
        }

        private void LeaveBecauseAnnulled()
        {
            CustomDialogWindow.ShowMessage(this, Strings.Game_Annulled);
            SwitchTo(_services.Windows.CreateMenu(_roomGateway.Session));
        }

        private void LeaveBecauseKicked()
        {
            CustomDialogWindow.ShowMessage(this, Strings.Lobby_KickedMessage);
            SwitchTo(_services.Windows.CreateMenu(_roomGateway.Session));
        }

        private void ApplyHostControls(RoomState room)
        {
            _playersPanel.ShowHostControls(_roomGateway.CreateMember(), room.HostId == _playerId);
        }

        private void ShowRoomPlayers(RoomState room)
        {
            _gamePlayers = GamePlayerFactory.UpdatePresence(_gamePlayers, room.Players);
            GamePlayersItemsControl.ItemsSource = _gamePlayers;
            _playersPanel.ShowPlayers(_gamePlayers);
        }

        private void HandleWindowClosing(object sender, CancelEventArgs e)
        {
            if (!_isCloseAllowed && _state != null && CurrentPhase != TurnPhase.Finished)
            {
                e.Cancel = true;

                if (!_isAskingToClose)
                {
                    _isAskingToClose = true;
                    Dispatcher.BeginInvoke(new Action(AskToClose));
                }
            }
        }

        private void AskToClose()
        {
            bool isConfirmed = CustomDialogWindow.Confirm(this, GetCloseQuestion());

            _isAskingToClose = false;

            if (isConfirmed && !_isClosed)
            {
                _isCloseAllowed = true;
                Close();
            }
        }

        private string GetCloseQuestion()
        {
            string question = Strings.Dialogs_CloseWindowWhileReconnecting;

            if (!_reconnectionPanel.IsReconnecting)
            {
                question = string.Format(
                    Strings.Dialogs_CloseWindowDuringMatch,
                    ReconnectWaitTracker.ReconnectSeconds);
            }

            return question;
        }

        private async void HandleWindowClosed(object sender, EventArgs e)
        {
            _isClosed = true;
            _clock.Stop();

            if (_isLeavingOnClose)
            {
                _services.Music.Play(MusicTrack.MenuTheme);
            }

            _reconnectionPanel.Stop();
            _services.ConnectionLoss.ReturningToLogin -= HandleReturnToLogin;
            _chatSession.Detach();
            _roomGateway.RoomChanged -= HandleRoomChanged;
            _gameGateway.GameChanged -= HandleGameChanged;
            await _gameGateway.CloseAsync();

            if (_isLeavingOnClose && !_isReturningToLogin)
            {
                await LobbyNavigator.LeaveRoomAsync(_chat, _roomGateway);
            }
        }

        private async void LeaveMatchButton_Click(object sender, RoutedEventArgs e)
        {
            var dialogContent = new DialogContent
            {
                Title = Strings.Game_Sidebar_ButtonLeave,
                Message = Strings.Dialogs_LeaveMatch,
                PrimaryButtonText = Strings.Dialogs_ButtonOK,
                SecondaryButtonText = Strings.Dialogs_ButtonIgnore
            };

            if (new CustomDialogWindow(dialogContent).ShowDialog() == true)
            {
                await LeaveMatchAsync();
            }
        }

        private async Task LeaveMatchAsync()
        {
            _roomGateway.Session.LastOfferedMatchCode = string.Empty;
            await LobbyNavigator.LeaveRoomAsync(_chat, _roomGateway);
            SwitchTo(_services.Windows.CreateMenu(_roomGateway.Session));
        }

        private void CopyCodeButton_Click(object sender, RoutedEventArgs e)
        {
            RoomCodeCopier.Copy(this, _logger, _roomGateway.CurrentRoom.Code);
        }

        private void HandlePotentialPointsChanged(object sender, EventArgs e)
        {
            if (_state != null)
            {
                RenderState();
            }
        }

        private void HandleReconnectingChanged(object sender, EventArgs e)
        {
            if (!_isClosed)
            {
                LanguageSwitcherControl.IsEnabled = !_reconnectionPanel.IsReconnecting;
                RollButton.IsEnabled = _state != null && CanRoll;
            }
        }

        private void HowToPlayButton_Click(object sender, RoutedEventArgs e)
        {
            new HowToPlayWindow(this).ShowDialog();
        }
    }
}
