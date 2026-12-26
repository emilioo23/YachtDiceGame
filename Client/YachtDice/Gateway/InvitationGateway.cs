using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YachtDice.FriendServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the invitations to a room.
    /// </summary>
    public class InvitationGateway : FriendGatewayBase<InvitationServiceClient, IInvitationService>
    {
        /// <summary>
        /// Invites a friend who is online to join the room where the player is.
        /// </summary>
        /// <param name="sender">Room and identifier of the player who invites.</param>
        /// <param name="friendName">Name of the friend to invite.</param>
        /// <returns>Whether the invitation reached the friend or why not.</returns>
        public async Task<InvitationResultCode> InviteToRoomAsync(RoomMember sender, string friendName)
        {
            InvitationResultCode result = await ExecuteAsync(client => client.InviteToRoom(sender, friendName));

            return result;
        }

        /// <summary>
        /// Gets the invitations to a room that the player received in the last day.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The invitations from the newest to the oldest.</returns>
        public async Task<List<ReceivedInvitation>> GetReceivedInvitationsAsync(string sessionToken)
        {
            ReceivedInvitation[] invitations =
                await ExecuteAsync(client => client.GetReceivedInvitations(sessionToken));

            return invitations.ToList();
        }
    }
}
