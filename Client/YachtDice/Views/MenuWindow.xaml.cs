using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Actions;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Rooms;
using YachtDice.Gateway;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Main navigation window of the game after logging in.
    /// </summary>
    public partial class MenuWindow : Window
    {
        private readonly AppLogger _logger;
        private readonly PlayerOverview _overview;
        private readonly RoomListGateway _roomListGateway;
        private readonly PlayerSession _session;
        private readonly FriendsController _friends;
        private readonly InvitationListener _invitationListener;

        /// <summary>
        /// Initializes the main menu for the given player.
        /// </summary>
        /// <param name="session">Session of the player who enters the menu.</param>
        /// <param name="overview">What the menu shows about the player.</param>
        /// <param name="roomListGateway">Connection that finds the match that the player left.</param>
        public MenuWindow(PlayerSession session, PlayerOverview overview, RoomListGateway roomListGateway)
        {
            InitializeComponent();
            JoinRoomCodeTextBox.TextChanged += JoinRoomCodeTextBox_TextChanged;
            JoinRoomCodeTextBox.MaxLength = RoomListItem.AccessCodeLength;
            DataObject.AddPastingHandler(JoinRoomCodeTextBox, JoinRoomCodeTextBox_Pasting);

            _logger = new AppLogger(GetType());
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _overview = overview ?? throw new ArgumentNullException(nameof(overview),
                LogMessages.NullDependencyMessage);
            _roomListGateway = roomListGateway ?? throw new ArgumentNullException(nameof(roomListGateway),
                LogMessages.NullDependencyMessage);
            PlayerCardControl.ShowPlayer(session);
            PlayerCardControl.EditRequested += OpenProfile;
            PlayerNameHeadingTextBlock.Text = GetGreetingName(session);
            LanguageSwitcherControl.ReopenWindowFunc =
                () => session.Services.Windows.CreateMenu(session);

            _invitationListener = new InvitationListener(this, session);
            _invitationListener.Start();

            _friends = session.Services.Windows.CreateController<FriendsController>(session);
            _friends.Attach(FriendsPanel);
            Closed += HandleWindowClosed;

            _ = GatewayCallRunner.RunAsync(this, _logger, () => LoadPlayerDataAsync(session.DisplayName));
        }

        private void JoinRoomCodeTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string codeWithoutLeadingSpaces = JoinRoomCodeTextBox.Text.TrimStart();

            if (codeWithoutLeadingSpaces != JoinRoomCodeTextBox.Text)
            {
                JoinRoomCodeTextBox.Text = codeWithoutLeadingSpaces;
                JoinRoomCodeTextBox.CaretIndex = codeWithoutLeadingSpaces.Length;
            }
        }

        private void JoinRoomCodeTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(DataFormats.UnicodeText))
            {
                string pastedText = (string)e.DataObject.GetData(DataFormats.UnicodeText);

                e.DataObject = new DataObject(DataFormats.UnicodeText, pastedText.TrimStart());
            }
        }

        private async Task LoadPlayerDataAsync(string playerName)
        {
            await ConnectPresenceAsync(playerName);
            await ShowPlayerStatisticsAsync(playerName);
            await ShowProfileAsync(playerName);
            await _overview.ShowNewAchievementsAsync(_session);
            await _friends.LoadAsync();
            await OfferPendingMatchAsync();
        }

        private static string GetGreetingName(PlayerSession session)
        {
            return string.IsNullOrWhiteSpace(session.FirstName) ? session.DisplayName : session.FirstName;
        }

        private async Task OfferPendingMatchAsync()
        {
            if (!_session.IsGuest)
            {
                string roomCode = await _roomListGateway.FindPendingRoomAsync(_session.SessionToken);

                await AskToReturnAsync(roomCode);
            }
        }

        private async Task AskToReturnAsync(string roomCode)
        {
            bool isNewOffer = roomCode.Length > 0 && roomCode != _session.LastOfferedMatchCode;

            if (isNewOffer)
            {
                _session.LastOfferedMatchCode = roomCode;

                if (CustomDialogWindow.Confirm(this, Strings.Menu_PendingMatchPrompt))
                {
                    await LobbyNavigator.JoinRoomAndOpenAsync(this, _session, roomCode);
                }
            }
        }

        private async Task ConnectPresenceAsync(string playerName)
        {
            if (!_session.IsGuest)
            {
                _session.Services.ConnectionLoss.Situation = ConnectionLossSituation.RegisteredPlayer;
                await _session.Presence.ConnectAsync(playerName, _session.SessionToken);
                _session.Services.ConnectionLoss.Watch(_session.Presence);
                _session.Services.ConnectionLoss.WatchSession(_session.Presence);
            }
        }

        private void HandleWindowClosed(object sender, EventArgs e)
        {
            _friends.Detach();
            _invitationListener.Stop();
        }

        private async Task ShowPlayerStatisticsAsync(string playerName)
        {
            PlayerStatistics statistics = await _overview.GetStatisticsAsync(playerName);

            if (statistics != null)
            {
                StatisticsPanelControl.Show(statistics);
                PlayerCardControl.ShowLevel(statistics.Level);
            }
        }

        private async Task ShowProfileAsync(string playerName)
        {
            if (!_session.IsGuest)
            {
                PlayerCardControl.ShowProfile(await _overview.GetProfileAsync(playerName));
            }
        }

        private async void CreateRoomButton_Click(object sender, RoutedEventArgs e)
        {
            var createRoomButton = (Button)sender;

            createRoomButton.IsEnabled = false;
            await LobbyNavigator.CreateRoomAndOpenAsync(this, _session);
            createRoomButton.IsEnabled = true;
        }

        private void RoomsNavButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _session.Services.Windows.Create<RoomsWindow, PlayerSession>(_session));
        }

        private void HistoryNavButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _session.Services.Windows.Create<HistoryWindow, PlayerSession>(_session));
        }

        private void LeaderboardNavButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(
                this,
                _session.Services.Windows.Create<LeaderboardWindow, PlayerSession>(_session));
        }

        private void HowToPlayNavButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(this, new HowToPlayWindow(_session));
        }

        private void SettingsNavButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _session.Services.Windows.Create<SettingsWindow, PlayerSession>(_session));
        }

        private void OpenProfile()
        {
            WindowNavigator.SwitchTo(this, _session.Services.Windows.Create<ProfileWindow, PlayerSession>(_session));
        }

        private async void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (CustomDialogWindow.Confirm(this, Strings.Dialogs_ConfirmLogout))
            {
                await Task.Run(() => _session.Presence.Disconnect());

                WindowNavigator.OpenLogin(this, _session.Services);
            }
        }

        private async void JoinRoomButton_Click(object sender, RoutedEventArgs e)
        {
            string roomCode = JoinRoomCodeTextBox.Text.Trim();

            if (string.IsNullOrEmpty(roomCode))
            {
                CustomDialogWindow.ShowMessage(this, Strings.MainMenu_Play_ErrorRequiredRoomCode);
            }
            else
            {
                var joinRoomButton = (Button)sender;

                joinRoomButton.IsEnabled = false;
                await LobbyNavigator.JoinRoomAndOpenAsync(this, _session, roomCode);
                joinRoomButton.IsEnabled = true;
            }
        }
    }
}
