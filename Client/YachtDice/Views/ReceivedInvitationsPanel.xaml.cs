using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Models;

namespace YachtDice.Views
{
    /// <summary>
    /// List of the invitations to a room that the player received in the last day, with a button to join each
    /// room that is still open. It is empty and has no header while there are no invitations.
    /// </summary>
    public partial class ReceivedInvitationsPanel : UserControl
    {
        /// <summary>
        /// Initializes the panel without invitations.
        /// </summary>
        public ReceivedInvitationsPanel()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Occurs when the player asks to join the room of an invitation. It gives the code of the room.
        /// </summary>
        public event Action<string> JoinRequested;

        /// <summary>
        /// Shows the invitations.
        /// </summary>
        /// <param name="invitations">Invitations that the player received.</param>
        public void ShowInvitations(IReadOnlyCollection<ReceivedInvitationRow> invitations)
        {
            bool hasInvitations = invitations.Count > 0;

            ReceivedInvitationsItemsControl.ItemsSource = invitations;
            InvitationsHeaderTextBlock.Visibility = hasInvitations ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Stops the player from asking again while a room is being joined.
        /// </summary>
        /// <param name="isJoining">True while the room is being joined.</param>
        public void SetJoining(bool isJoining)
        {
            ReceivedInvitationsItemsControl.IsEnabled = !isJoining;
        }

        private void JoinInvitationButton_Click(object sender, RoutedEventArgs e)
        {
            JoinRequested?.Invoke((string)((FrameworkElement)sender).Tag);
        }
    }
}
