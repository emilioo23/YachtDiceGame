using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Players;
using YachtDice.FriendServiceReference;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// List of the invitations to a room that the player received in the last day, with a button to join each
    /// room that is still open. It is empty and has no header while there are no invitations.
    /// </summary>
    public partial class ReceivedInvitationsPanel : UserControl
    {
        private readonly PlayerSession _session;
        private readonly InvitationGateway _invitationGateway;

        /// <summary>
        /// Initializes the panel without invitations.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="invitationGateway">Entry point to the invitations of the server.</param>
        public ReceivedInvitationsPanel(PlayerSession session, InvitationGateway invitationGateway)
        {
            InitializeComponent();
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _invitationGateway = invitationGateway ?? throw new ArgumentNullException(nameof(invitationGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Asks the server for the invitations and shows them.
        /// </summary>
        /// <returns>A task that finishes when the invitations are shown.</returns>
        public async Task LoadAsync()
        {
            List<ReceivedInvitation> invitations =
                await _invitationGateway.GetReceivedInvitationsAsync(_session.SessionToken);
            List<ReceivedInvitationRow> rows = invitations.Select(ToInvitationRow).ToList();

            ReceivedInvitationsList.ItemsSource = rows;
            InvitationsHeaderTextBlock.Visibility = rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        private static ReceivedInvitationRow ToInvitationRow(ReceivedInvitation invitation)
        {
            var invitationRow = new ReceivedInvitationRow
            {
                SenderName = invitation.SenderName,
                Initial = InitialLetter.From(invitation.SenderName, Strings.Global_UnknownInitial),
                DetailText = ReceivedInvitationTexts.Describe(invitation),
                RoomCode = invitation.RoomCode,
                CanJoin = invitation.IsRoomOpen
            };

            return invitationRow;
        }

        private async void JoinInvitationButton_Click(object sender, RoutedEventArgs e)
        {
            var joinInvitationButton = (Button)sender;

            joinInvitationButton.IsEnabled = false;
            await LobbyNavigator.JoinRoomAndOpenAsync(
                Window.GetWindow(this),
                _session,
                (string)joinInvitationButton.Tag);
            joinInvitationButton.IsEnabled = true;
        }
    }
}
