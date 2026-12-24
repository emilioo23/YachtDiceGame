using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Models;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// List of the friends of the player inside the waiting room. A right click on a friend who is online
    /// offers to invite the friend to the room. It only shows the friends and tells with an event who was
    /// chosen; the window sends the invitation.
    /// </summary>
    public partial class InviteFriendsPanel : UserControl
    {
        /// <summary>
        /// Initializes the panel without friends.
        /// </summary>
        public InviteFriendsPanel()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Occurs when the player chooses a friend to invite. It gives the name of the friend.
        /// </summary>
        public event Action<string> FriendInvited;

        /// <summary>
        /// Shows the friends of the player, or a notice if there are none.
        /// </summary>
        /// <param name="friends">Friends in the order in which they are shown.</param>
        public void ShowFriends(IReadOnlyList<FriendItem> friends)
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

        /// <summary>
        /// Shows a text in place of the friends, such as why they could not be loaded.
        /// </summary>
        /// <param name="notice">Text to show.</param>
        public void ShowNotice(string notice)
        {
            NoticeTextBlock.Text = notice;
            NoticeTextBlock.Visibility = Visibility.Visible;
            FriendsScrollViewer.Visibility = Visibility.Collapsed;
            HintTextBlock.Visibility = Visibility.Collapsed;
        }

        private void InviteButton_Click(object sender, RoutedEventArgs e)
        {
            FriendInvited?.Invoke((string)((FrameworkElement)sender).Tag);
        }
    }
}
