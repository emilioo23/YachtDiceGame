using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Actions;
using YachtDice.Client.Logic.Logging;
using YachtDice.FriendServiceReference;
using YachtDice.Gateway;
using YachtDice.Mapping;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// List of the friends of the player inside the waiting room. A right click on a friend who is online
    /// offers to invite the friend to the room.
    /// </summary>
    public partial class InviteFriendsPanel : UserControl
    {
        private readonly PlayerSession _session;
        private readonly FriendInviter _friendInviter;

        private Dictionary<string, int> _friends = new Dictionary<string, int>();
        private RoomMember _sender;

        /// <summary>
        /// Initializes the panel without friends.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="friendInviter">Reads the friends and sends the invitations.</param>
        public InviteFriendsPanel(PlayerSession session, FriendInviter friendInviter)
        {
            InitializeComponent();
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _friendInviter = friendInviter ?? throw new ArgumentNullException(nameof(friendInviter),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Shows the friends and keeps the list up to date while they connect and disconnect.
        /// </summary>
        /// <param name="sender">Room and identifier of the player who sends the invitations.</param>
        public void Start(RoomMember sender)
        {
            _sender = sender;

            if (_session.IsGuest)
            {
                ShowNotice(Strings.Lobby_Friends_GuestNotice);
            }
            else
            {
                _session.Presence.PlayersChanged += HandlePresenceChanged;
                _session.Presence.FriendsChanged += HandlePresenceChanged;
                _ = LoadFriendsAsync();
            }
        }

        /// <summary>
        /// Stops updating the list. The window calls it when it closes.
        /// </summary>
        public void Stop()
        {
            _session.Presence.PlayersChanged -= HandlePresenceChanged;
            _session.Presence.FriendsChanged -= HandlePresenceChanged;
        }

        private void HandlePresenceChanged()
        {
            Dispatcher.BeginInvoke(new Func<Task>(LoadFriendsAsync));
        }

        private async Task LoadFriendsAsync()
        {
            try
            {
                _friends = await _friendInviter.GetFriendsAsync(_session);
                ShowFriends();
            }
            catch (GatewayException ex)
            {
                ShowNotice(GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
        }

        private void ShowFriends()
        {
            List<string> onlineNames = _session.Presence.OnlinePlayers;

            ShowItems(FriendItemFactory.CreateOnline(_friends, onlineNames)
                .Concat(FriendItemFactory.CreateOffline(_friends, onlineNames))
                .ToList());
        }

        private void ShowItems(IReadOnlyList<FriendItem> friends)
        {
            FriendsItemsControl.ItemsSource = friends;

            if (friends.Any())
            {
                NoticeTextBlock.Visibility = Visibility.Collapsed;
                HintTextBlock.Visibility = Visibility.Visible;
                FriendsScrollViewer.Visibility = Visibility.Visible;
            }
            else
            {
                ShowNotice(Strings.Lobby_Friends_Empty);
            }
        }

        private void ShowNotice(string notice)
        {
            NoticeTextBlock.Text = notice;
            NoticeTextBlock.Visibility = Visibility.Visible;
            FriendsScrollViewer.Visibility = Visibility.Collapsed;
            HintTextBlock.Visibility = Visibility.Collapsed;
        }

        private async void InviteButton_Click(object sender, RoutedEventArgs e)
        {
            var friendName = (string)((FrameworkElement)sender).Tag;

            CustomDialogWindow.ShowMessage(
                Window.GetWindow(this),
                await _friendInviter.InviteAsync(_sender, friendName));
        }
    }
}
