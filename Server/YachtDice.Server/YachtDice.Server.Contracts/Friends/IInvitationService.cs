using System.Collections.Generic;
using System.ServiceModel;
using YachtDice.Server.Contracts.Rooms;

namespace YachtDice.Server.Contracts.Friends
{
    /// <summary>
    /// Operations that let the players invite their friends to a room.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IInvitationService
    {
        /// <summary>
        /// Invites a friend who is online to join the room where the player is.
        /// </summary>
        /// <param name="sender">Room and identifier of the player who invites.</param>
        /// <param name="friendName">Name of the friend to invite.</param>
        /// <returns>Whether the invitation reached the friend or why not.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        InvitationResultCode InviteToRoom(RoomMember sender, string friendName);

        /// <summary>
        /// Gets the invitations to a room that the player received in the last day, from the newest to the oldest.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The invitations, or an empty list if there is none.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        List<ReceivedInvitation> GetReceivedInvitations(string sessionToken);
    }
}
