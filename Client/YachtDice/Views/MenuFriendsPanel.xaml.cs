using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Models;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Column of the menu with the friends of the player and their requests. The invitations and the blocked
    /// players have their own panels inside this one.
    /// </summary>
    public partial class MenuFriendsPanel : UserControl
    {
        /// <summary>
        /// Initializes the panel without friends.
        /// </summary>
        public MenuFriendsPanel()
        {
            InitializeComponent();
            OwnUsernameTextBox.MaxLength = RegistrationLimits.UsernameMaxLength;
            FriendUsernameTextBox.MaxLength = RegistrationLimits.UsernameMaxLength;
        }

        /// <summary>
        /// Occurs when the player asks to add a friend. It gives the username that the player wrote.
        /// </summary>
        public event Action<string> FriendSubmitted;

        /// <summary>
        /// Occurs when the player accepts a request. It gives the name of who sent it.
        /// </summary>
        public event Action<string> RequestAccepted;

        /// <summary>
        /// Occurs when the player rejects a request. It gives the name of who sent it.
        /// </summary>
        public event Action<string> RequestRejected;

        /// <summary>
        /// Occurs when the player asks to remove a friend. It gives the name of the friend.
        /// </summary>
        public event Action<string> RemoveRequested;

        /// <summary>
        /// Occurs when the player asks to block a friend. It gives the name of the friend.
        /// </summary>
        public event Action<string> BlockRequested;

        /// <summary>
        /// Gets the panel with the invitations that the player received.
        /// </summary>
        public ReceivedInvitationsPanel Invitations
        {
            get { return InvitationsPanel; }
        }

        /// <summary>
        /// Gets the panel with the players that the player blocked.
        /// </summary>
        public BlockedPlayersPanel BlockedPlayers
        {
            get { return BlockedPanel; }
        }

        /// <summary>
        /// Shows the username that the player gives to others to be added.
        /// </summary>
        /// <param name="username">Username of the player.</param>
        public void ShowOwnUsername(string username)
        {
            OwnUsernameTextBox.Text = username;
        }

        /// <summary>
        /// Shows the players who want to be friends of the player.
        /// </summary>
        /// <param name="requesters">Players who sent a request.</param>
        public void ShowRequests(IReadOnlyCollection<FriendItem> requesters)
        {
            RequestsItemsControl.ItemsSource = requesters;
        }

        /// <summary>
        /// Shows the friends of the player and how many are online.
        /// </summary>
        /// <param name="onlineFriends">Friends who are connected.</param>
        /// <param name="offlineFriends">Friends who are not connected.</param>
        public void ShowFriends(
            IReadOnlyCollection<FriendItem> onlineFriends,
            IReadOnlyCollection<FriendItem> offlineFriends)
        {
            string onlineCountText = string.Format(Strings.MainMenu_Friends_OnlineCount, onlineFriends.Count);

            InMatchFriendsItemsControl.ItemsSource = new List<FriendItem>();
            OnlineFriendsItemsControl.ItemsSource = onlineFriends;
            OfflineFriendsItemsControl.ItemsSource = offlineFriends;
            OnlineCountBadgeTextBlock.Text = onlineCountText;
            OnlineHeaderTextBlock.Text = onlineCountText;
        }

        /// <summary>
        /// Clears the username of the friend that the player wrote.
        /// </summary>
        public void ClearFriendUsername()
        {
            FriendUsernameTextBox.Clear();
        }

        /// <summary>
        /// Stops the player from asking again while a request is being sent.
        /// </summary>
        /// <param name="isSending">True while the request is being sent.</param>
        public void SetSending(bool isSending)
        {
            AddFriendButton.IsEnabled = !isSending;
        }

        /// <summary>
        /// Stops the player from answering again while an answer is being sent.
        /// </summary>
        /// <param name="isAnswering">True while the answer is being sent.</param>
        public void SetAnswering(bool isAnswering)
        {
            RequestsItemsControl.IsEnabled = !isAnswering;
        }

        private static string ReadTag(FrameworkElement clickedElement)
        {
            return (string)clickedElement.Tag;
        }

        private void AddFriendButton_Click(object sender, RoutedEventArgs e)
        {
            FriendSubmitted?.Invoke(FriendUsernameTextBox.Text);
        }

        private void AcceptRequestButton_Click(object sender, RoutedEventArgs e)
        {
            RequestAccepted?.Invoke(ReadTag((FrameworkElement)sender));
        }

        private void RejectRequestButton_Click(object sender, RoutedEventArgs e)
        {
            RequestRejected?.Invoke(ReadTag((FrameworkElement)sender));
        }

        private void RemoveFriendButton_Click(object sender, RoutedEventArgs e)
        {
            RemoveRequested?.Invoke(ReadTag((FrameworkElement)sender));
        }

        private void BlockFriendButton_Click(object sender, RoutedEventArgs e)
        {
            BlockRequested?.Invoke(ReadTag((FrameworkElement)sender));
        }
    }
}
