using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Models;

namespace YachtDice.Views
{
    /// <summary>
    /// List of the players that the player blocked, with a button to unblock each one. It is empty and has no
    /// header while nobody is blocked.
    /// </summary>
    public partial class BlockedPlayersPanel : UserControl
    {
        /// <summary>
        /// Initializes the panel without players.
        /// </summary>
        public BlockedPlayersPanel()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Occurs when the player asks to unblock someone. It gives the name of the blocked player.
        /// </summary>
        public event Action<string> UnblockRequested;

        /// <summary>
        /// Shows the blocked players.
        /// </summary>
        /// <param name="blockedPlayers">Players that the player blocked.</param>
        public void ShowPlayers(IReadOnlyCollection<FriendItem> blockedPlayers)
        {
            bool hasPlayers = blockedPlayers.Count > 0;

            BlockedPlayersItemsControl.ItemsSource = blockedPlayers;
            BlockedHeaderTextBlock.Visibility = hasPlayers ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UnblockPlayerButton_Click(object sender, RoutedEventArgs e)
        {
            UnblockRequested?.Invoke((string)((FrameworkElement)sender).Tag);
        }
    }
}
