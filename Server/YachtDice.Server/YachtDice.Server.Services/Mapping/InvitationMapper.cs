using System.Collections.Generic;
using System.Linq;

namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.Friends;
    using LogicFriends = YachtDice.Server.Logic.Friends;
    using PresenceContracts = YachtDice.Server.Contracts.Presence;

    /// <summary>
    /// Creates the invitations to a room that are sent to the clients.
    /// </summary>
    internal static class InvitationMapper
    {
        /// <summary>
        /// Creates the invitation that a friend who is online receives.
        /// </summary>
        /// <param name="senderName">Name of the player who invites.</param>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>The invitation for the client of the friend.</returns>
        public static PresenceContracts.RoomInvitation ToRoomInvitation(string senderName, string roomCode)
        {
            var invitation = new PresenceContracts.RoomInvitation
            {
                SenderName = senderName,
                RoomCode = roomCode
            };

            return invitation;
        }

        /// <summary>
        /// Creates the data contracts of the invitations that a player received.
        /// </summary>
        /// <param name="invitations">Invitations of the logic layer.</param>
        /// <returns>The invitations for the client.</returns>
        public static List<Contracts.ReceivedInvitation> ToContract(List<LogicFriends.ReceivedInvitation> invitations)
        {
            return invitations.Select(ToContract).ToList();
        }

        private static Contracts.ReceivedInvitation ToContract(LogicFriends.ReceivedInvitation invitation)
        {
            var contract = new Contracts.ReceivedInvitation
            {
                SenderName = invitation.SenderName,
                RoomCode = invitation.RoomCode,
                SentAt = invitation.SentAt,
                IsRoomOpen = invitation.IsRoomOpen
            };

            return contract;
        }
    }
}