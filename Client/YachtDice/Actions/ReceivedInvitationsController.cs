using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Players;
using YachtDice.FriendServiceReference;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.Resources;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Lists in the menu the invitations that the player received and takes the player to the room of one.
    /// </summary>
    public sealed class ReceivedInvitationsController : PanelController<ReceivedInvitationsPanel>
    {
        private readonly InvitationGateway _invitationGateway;

        /// <summary>
        /// Initializes the controller without a panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="invitationGateway">Entry point to the invitations of the server.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public ReceivedInvitationsController(PlayerSession session, InvitationGateway invitationGateway)
            : base(session)
        {
            _invitationGateway = invitationGateway ?? throw new ArgumentNullException(nameof(invitationGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Asks the server for the invitations and shows them.
        /// </summary>
        /// <returns>A task that finishes when the invitations are shown.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task LoadAsync()
        {
            List<ReceivedInvitation> invitations =
                await _invitationGateway.GetReceivedInvitationsAsync(Session.SessionToken);

            Panel.ShowInvitations(invitations.Select(ToInvitationRow).ToList());
        }

        /// <summary>
        /// Subscribes to the events of the panel.
        /// </summary>
        protected override void SubscribeToPanel()
        {
            Panel.JoinRequested += HandleJoinRequested;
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

        private void HandleJoinRequested(string roomCode)
        {
            _ = JoinRoomAsync(roomCode);
        }

        private async Task JoinRoomAsync(string roomCode)
        {
            Panel.SetJoining(true);
            await RunAsync(() => LobbyNavigator.JoinRoomAndOpenAsync(OwnerWindow, Session, roomCode));
            Panel.SetJoining(false);
        }
    }
}
