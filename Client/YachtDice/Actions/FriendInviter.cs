using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.FriendServiceReference;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;

namespace YachtDice.Actions
{
    /// <summary>
    /// Finds the friends of a player who waits inside a room and invites them to that room.
    /// </summary>
    public sealed class FriendInviter
    {
        private readonly FriendListGateway _friendListGateway;
        private readonly InvitationGateway _invitationGateway;

        /// <summary>
        /// Initializes the inviter with the gateways that it needs.
        /// </summary>
        /// <param name="friendListGateway">Entry point to the friends of the player.</param>
        /// <param name="invitationGateway">Entry point to the invitations to a room.</param>
        public FriendInviter(FriendListGateway friendListGateway, InvitationGateway invitationGateway)
        {
            _friendListGateway = friendListGateway
                ?? throw new ArgumentNullException(nameof(friendListGateway), LogMessages.NullDependencyMessage);
            _invitationGateway = invitationGateway
                ?? throw new ArgumentNullException(nameof(invitationGateway), LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Gets the friends of the player with the avatar that each one shows.
        /// </summary>
        /// <param name="session">Session of the player.</param>
        /// <returns>The avatar of each friend by name.</returns>
        public async Task<Dictionary<string, int>> GetFriendsAsync(PlayerSession session)
        {
            return await _friendListGateway.GetFriendsAsync(session.SessionToken, session.DisplayName);
        }

        /// <summary>
        /// Invites a friend to the room and describes the outcome.
        /// </summary>
        /// <param name="sender">Room and identifier of the player who invites.</param>
        /// <param name="friendName">Name of the friend to invite.</param>
        /// <returns>The text that tells the player whether the invitation arrived or why not.</returns>
        public async Task<string> InviteAsync(RoomMember sender, string friendName)
        {
            string message;

            try
            {
                InvitationResultCode result = await _invitationGateway.InviteToRoomAsync(sender, friendName);

                message = InvitationResultMessages.GetMessage(result, friendName);
            }
            catch (GatewayException ex)
            {
                message = GatewayErrorMessages.GetMessage(ex.ErrorCode);
            }

            return message;
        }
    }
}
