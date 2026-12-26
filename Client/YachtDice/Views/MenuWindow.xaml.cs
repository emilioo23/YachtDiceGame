using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Players;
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
        private const int DefaultPlayerLevel = 1;
        private const double LevelBarAnimationSeconds = 0.8;

        private readonly AppLogger _logger;
        private readonly PlayerOverview _overview;
        private readonly PlayerSession _session;
        private readonly MenuFriendsPanel _friendsPanel;
        private readonly InvitationListener _invitationListener;

        /// <summary>
        /// Initializes the main menu for the given player.
        /// </summary>
        /// <param name="session">Session of the player who enters the menu.</param>
        /// <param name="overview">What the menu shows about the player.</param>
        public MenuWindow(PlayerSession session, PlayerOverview overview)
        {
            InitializeComponent();
            JoinRoomCodeTextBox.MaxLength = RoomListItem.AccessCodeLength;

            _logger = new AppLogger(GetType());
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _overview = overview ?? throw new ArgumentNullException(nameof(overview),
                LogMessages.NullDependencyMessage);
            PlayerNameTextBlock.Text = session.DisplayName;
            EditProfileButton.IsEnabled = !session.IsGuest;
            PlayerNameHeadingTextBlock.Text = GetGreetingName(session);
            PlayerInitialTextBlock.Text = InitialLetter.From(session.DisplayName, Strings.Global_UnknownInitial);
            PlayerLevelTextBlock.Text = string.Format(Strings.MainMenu_PlayerLevel, DefaultPlayerLevel);
            LanguageSwitcherControl.ReopenWindowFunc =
                () => session.Services.Windows.CreateMenu(session);

            _invitationListener = new InvitationListener(this, session);
            _invitationListener.Start();

            _friendsPanel = session.Services.Windows.CreatePanel<MenuFriendsPanel>(session);
            _friendsPanel.Start();
            FriendsHost.Content = _friendsPanel;
            Closed += HandleWindowClosed;

            _ = GatewayCallRunner.RunAsync(this, _logger, () => LoadPlayerDataAsync(session.DisplayName));
        }

        private async Task LoadPlayerDataAsync(string playerName)
        {
            await ConnectPresenceAsync(playerName);
            await ShowPlayerStatisticsAsync(playerName);
            await LoadAvatarAsync(playerName);
            await _overview.ShowNewAchievementsAsync(_session);
            await _friendsPanel.LoadAsync();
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
                string roomCode = await _overview.FindPendingRoomAsync(_session.SessionToken);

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
            _friendsPanel.Stop();
            _invitationListener.Stop();
        }

        private async Task ShowPlayerStatisticsAsync(string playerName)
        {
            PlayerStatistics statistics = await _overview.GetStatisticsAsync(playerName);
            ShowStatistics(statistics);
        }

        private async Task LoadAvatarAsync(string playerName)
        {
            if (!_session.IsGuest)
            {
                PlayerProfile profile = await _overview.GetProfileAsync(playerName);

                AnimateLevelBar(LevelProgress.GetFraction(
                    profile.Experience,
                    profile.LevelStartExperience,
                    profile.NextLevelExperience));
                PlayerTitleTextBlock.Text = ProgressTexts.GetTitleName(profile.TitleId);
                ShowFlag(profile.FlagCode);
                PlayerAvatarImage.Source = AvatarImages.Get(profile.AvatarId);
                PlayerAvatarImage.Visibility = Visibility.Visible;
                PlayerInitialTextBlock.Visibility = Visibility.Collapsed;
            }
        }

        private void AnimateLevelBar(double fraction)
        {
            var growth = new DoubleAnimation(
                LevelProgress.EmptyFraction,
                fraction,
                TimeSpan.FromSeconds(LevelBarAnimationSeconds))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            LevelBarScale.BeginAnimation(ScaleTransform.ScaleXProperty, growth);
        }

        private void ShowFlag(string flagCode)
        {
            bool hasFlag = FlagCodes.IsKnown(flagCode);

            PlayerFlagImage.Source = null;
            PlayerFlagImage.Visibility = Visibility.Collapsed;

            if (hasFlag)
            {
                PlayerFlagImage.Source = FlagImages.Get(flagCode);
                PlayerFlagImage.Visibility = Visibility.Visible;
            }
        }

        private void ShowStatistics(PlayerStatistics statistics)
        {
            if (statistics != null)
            {
                StatGamesTextBlock.Text = statistics.GamesPlayed.ToString();
                StatWinsTextBlock.Text = statistics.Wins.ToString();
                StatBestScoreTextBlock.Text = statistics.BestScore.ToString();
                StatWinRateTextBlock.Text = string.Format(
                    Strings.Global_FormatPercentage,
                    statistics.WinRatePercentage);
                PlayerLevelTextBlock.Text = string.Format(Strings.MainMenu_PlayerLevel, statistics.Level);
                StatComputerTextBlock.Text = string.Format(
                    Strings.MainMenu_Play_StatComputer,
                    statistics.GamesAgainstComputer,
                    statistics.WinsAgainstComputer);
            }
        }

        private async void CreateRoomButton_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;

            button.IsEnabled = false;
            await LobbyNavigator.CreateRoomAndOpenAsync(this, _session);
            button.IsEnabled = true;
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

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _session.Services.Windows.Create<ProfileWindow, PlayerSession>(_session));
        }

        private async void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (CustomDialogWindow.Confirm(this, Strings.Dialogs_ConfirmLogout))
            {
                await Task.Run(() => _session.Presence.Disconnect());

                WindowNavigator.SwitchTo(this, _session.Services.Windows.Create<LoginWindow>());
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
                var button = (Button)sender;

                button.IsEnabled = false;
                await LobbyNavigator.JoinRoomAndOpenAsync(this, _session, roomCode);
                button.IsEnabled = true;
            }
        }
    }
}
