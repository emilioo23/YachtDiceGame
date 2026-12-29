using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Actions;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.FriendServiceReference;
using YachtDice.Gateway;
using YachtDice.Mapping;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Column of the menu with the friends of the player: it adds and removes friends, answers the requests and
    /// shows who is online. The invitations and the blocked players have their own panels inside this one.
    /// </summary>
    public partial class MenuFriendsPanel : UserControl
    {
        private readonly PlayerSession _session;
        private readonly FriendGateway _friendGateway;
        private readonly FriendListGateway _friendListGateway;
        private readonly ReceivedInvitationsPanel _invitations;
        private readonly BlockedPlayersPanel _blockedPlayers;
        private readonly AppLogger _logger = new AppLogger(typeof(MenuFriendsPanel));
        private Dictionary<string, int> _friends = new Dictionary<string, int>();

        /// <summary>
        /// Initializes the panel without friends.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="friendGateway">Entry point to the friend requests of the server.</param>
        /// <param name="friendListGateway">Entry point to the friends of the player.</param>
        public MenuFriendsPanel(
            PlayerSession session,
            FriendGateway friendGateway,
            FriendListGateway friendListGateway)
        {
            InitializeComponent();
            OwnUsernameTextBox.MaxLength = RegistrationLimits.UsernameMaxLength;
            FriendUsernameTextBox.MaxLength = RegistrationLimits.UsernameMaxLength;

            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _friendGateway = friendGateway ?? throw new ArgumentNullException(nameof(friendGateway),
                LogMessages.NullDependencyMessage);
            _friendListGateway = friendListGateway ?? throw new ArgumentNullException(nameof(friendListGateway),
                LogMessages.NullDependencyMessage);
            _invitations = session.Services.Windows.CreatePanel<ReceivedInvitationsPanel>(session);
            _blockedPlayers = session.Services.Windows.CreatePanel<BlockedPlayersPanel>(session);
            InvitationsHost.Content = _invitations;
            BlockedPlayersHost.Content = _blockedPlayers;
            ShowOnlinePlayers();
        }

        /// <summary>
        /// Starts to update the friends when someone connects, leaves or changes a friendship.
        /// </summary>
        public void Start()
        {
            _session.Presence.PlayersChanged += HandlePlayersChanged;
            _session.Presence.FriendsChanged += HandleFriendsChanged;
            _blockedPlayers.BlocksChanged += RefreshFriends;
        }

        /// <summary>
        /// Stops updating the friends. The window calls it when it closes.
        /// </summary>
        public void Stop()
        {
            _session.Presence.PlayersChanged -= HandlePlayersChanged;
            _session.Presence.FriendsChanged -= HandleFriendsChanged;
            _blockedPlayers.BlocksChanged -= RefreshFriends;
        }

        /// <summary>
        /// Asks the server for the friends, the requests, the invitations and the blocked players and shows them.
        /// A guest has none, so nothing is asked for a guest.
        /// </summary>
        /// <returns>A task that finishes when everything is shown.</returns>
        public async Task LoadAsync()
        {
            if (!_session.IsGuest)
            {
                _friends = await _friendListGateway.GetFriendsAsync(_session.SessionToken, _session.DisplayName);
                List<string> requesterNames = await _friendGateway.GetRequestsAsync(_session.SessionToken);
                OwnUsernameTextBox.Text = await _friendListGateway.GetUsernameAsync(_session.SessionToken);

                var requestPresence = new FriendPresence(Strings.Friends_Status_WantsFriend, false);

                RequestsList.ItemsSource = FriendItemFactory.Create(requesterNames, requestPresence);
                ShowOnlinePlayers();
                await _invitations.LoadAsync();
                await _blockedPlayers.LoadAsync();
            }
        }

        private static string ReadTag(FrameworkElement clickedElement)
        {
            return (string)clickedElement.Tag;
        }

        private void HandlePlayersChanged()
        {
            Dispatcher.BeginInvoke(new Action(ShowOnlinePlayers));
        }

        private void HandleFriendsChanged()
        {
            Dispatcher.BeginInvoke(new Action(RefreshFriends));
        }

        private void RefreshFriends()
        {
            _ = RunAsync(LoadAsync);
        }

        private Task RunAsync(Func<Task> gatewayCall)
        {
            return GatewayCallRunner.RunAsync(Window.GetWindow(this), _logger, gatewayCall);
        }

        private void ShowOnlinePlayers()
        {
            List<string> onlineNames = _session.Presence.OnlinePlayers;
            List<FriendItem> onlineFriends = FriendItemFactory.CreateOnline(_friends, onlineNames);
            List<FriendItem> offlineFriends = FriendItemFactory.CreateOffline(_friends, onlineNames);

            InMatchFriendsList.ItemsSource = new List<FriendItem>();
            OnlineFriendsList.ItemsSource = onlineFriends;
            OfflineFriendsList.ItemsSource = offlineFriends;
            string onlineCountText = string.Format(Strings.MainMenu_Friends_OnlineCount, onlineFriends.Count);
            OnlineCountBadgeTextBlock.Text = onlineCountText;
            OnlineHeaderTextBlock.Text = onlineCountText;
        }

        private async void AddFriendButton_Click(object sender, RoutedEventArgs e)
        {
            AddFriendButton.IsEnabled = false;
            await RunAsync(SendFriendRequestAsync);
            AddFriendButton.IsEnabled = true;
        }

        private async void AcceptRequestButton_Click(object sender, RoutedEventArgs e)
        {
            await AnswerRequestAsync((Button)sender, true);
        }

        private async void RejectRequestButton_Click(object sender, RoutedEventArgs e)
        {
            await AnswerRequestAsync((Button)sender, false);
        }

        private async void RemoveFriendButton_Click(object sender, RoutedEventArgs e)
        {
            string friendName = ReadTag((FrameworkElement)sender);

            if (CustomDialogWindow.Confirm(Window.GetWindow(this), Strings.Dialogs_DeleteFriend))
            {
                await RunAsync(() => RemoveFriendAsync(friendName));
            }
        }

        private async void BlockFriendButton_Click(object sender, RoutedEventArgs e)
        {
            await _blockedPlayers.ConfirmBlockAsync(ReadTag((FrameworkElement)sender));
        }

        private async Task SendFriendRequestAsync()
        {
            FriendRequestResultCode result =
                await _friendGateway.SendRequestAsync(_session.SessionToken, FriendUsernameTextBox.Text);

            CustomDialogWindow.ShowMessage(Window.GetWindow(this), FriendRequestMessages.GetMessage(result));

            if (result == FriendRequestResultCode.RequestSent)
            {
                FriendUsernameTextBox.Clear();
                await LoadAsync();
            }
        }

        private async Task AnswerRequestAsync(Button answerButton, bool isAccepted)
        {
            var answer = new FriendRequestAnswer { RequesterName = ReadTag(answerButton), IsAccepted = isAccepted };

            answerButton.IsEnabled = false;
            await RunAsync(() => RespondToRequestAsync(answer));
            answerButton.IsEnabled = true;
        }

        private async Task RespondToRequestAsync(FriendRequestAnswer answer)
        {
            FriendActionResultCode result = await _friendGateway.RespondAsync(_session.SessionToken, answer);

            if (result == FriendActionResultCode.FriendLimitReached)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Friends_Result_FriendLimitReached);
            }

            await LoadAsync();
        }

        private async Task RemoveFriendAsync(string friendName)
        {
            await _friendGateway.RemoveFriendAsync(_session.SessionToken, friendName);
            await LoadAsync();
        }
    }
}
