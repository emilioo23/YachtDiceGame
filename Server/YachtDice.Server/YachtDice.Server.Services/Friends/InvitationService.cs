using System;
using System.Collections.Generic;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;
using YachtDice.Server.Services.Presence;

namespace YachtDice.Server.Services.Friends
{
    using Contracts = YachtDice.Server.Contracts.Friends;
    using LogicFriends = YachtDice.Server.Logic.Friends;
    using LogicRooms = YachtDice.Server.Logic.Rooms;
    using PresenceContracts = YachtDice.Server.Contracts.Presence;
    using RoomContracts = YachtDice.Server.Contracts.Rooms;

    /// <summary>
    /// Sends the invitations to a room and shows the ones that a player received.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class InvitationService : ServiceBase, Contracts.IInvitationService
    {
        private readonly LogicFriends.IRoomInvitationService _invitationService;
        private readonly IPlayerNotifier _notifier;

        /// <summary>
        /// Initializes a new instance of the InvitationService class.
        /// </summary>
        /// <param name="invitationService">The service that applies the rules of the invitations to a room.</param>
        /// <param name="notifier">The component that warns the players who are online.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public InvitationService(
            LogicFriends.IRoomInvitationService invitationService,
            IPlayerNotifier notifier,
            SessionAccess access)
            : base(access)
        {
            _invitationService = invitationService
                ?? throw new ArgumentNullException(nameof(invitationService),
                    LogMessages.InvitationNullDependencyMessage);
            _notifier = notifier
                ?? throw new ArgumentNullException(nameof(notifier), LogMessages.InvitationNullDependencyMessage);
        }

        /// <summary>
        /// Invites a friend who is online to join the room where the player is.
        /// </summary>
        /// <param name="sender">Room and identifier of the player who invites.</param>
        /// <param name="friendName">Name of the friend to invite.</param>
        /// <returns>Whether the invitation reached the friend or why not.</returns>
        public Contracts.InvitationResultCode InviteToRoom(RoomContracts.RoomMember sender, string friendName)
        {
            Contracts.InvitationResultCode result =
                Execute(sender, () => SendInvitation(Mapping.RoomMapper.ToLogic(sender), friendName));

            return result;
        }

        /// <summary>
        /// Gets the invitations to a room that the player received in the last day, from the newest to the oldest.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The invitations, or an empty list if there is none.</returns>
        public List<Contracts.ReceivedInvitation> GetReceivedInvitations(string sessionToken)
        {
            List<Contracts.ReceivedInvitation> invitations =
                ExecuteForPlayer(sessionToken, playerName => LoadReceivedInvitations(playerName));

            return invitations;
        }

        private Contracts.InvitationResultCode SendInvitation(LogicRooms.RoomMember sender, string friendName)
        {
            LogicFriends.InvitationCheckResult result = _invitationService.CheckInvitation(sender, friendName);
            Contracts.InvitationResultCode invitationResultCode;

            if (result.Status == LogicFriends.InvitationCheckStatus.Allowed)
            {
                PresenceContracts.RoomInvitation invitation =
                    Mapping.InvitationMapper.ToRoomInvitation(result.SenderName, sender.RoomCode);

                invitationResultCode = Deliver(friendName, invitation);

                if (invitationResultCode == Contracts.InvitationResultCode.Sent)
                {
                    _invitationService.SaveInvitation(result.SenderName, friendName, sender.RoomCode);
                }
            }
            else
            {
                invitationResultCode =
                    Mapping.EnumMapper.Map<LogicFriends.InvitationCheckStatus, Contracts.InvitationResultCode>(
                        result.Status);
            }

            return invitationResultCode;
        }

        private List<Contracts.ReceivedInvitation> LoadReceivedInvitations(string displayName)
        {
            return Mapping.InvitationMapper.ToContract(_invitationService.GetReceivedInvitations(displayName));
        }

        private Contracts.InvitationResultCode Deliver(string friendName, PresenceContracts.RoomInvitation invitation)
        {
            bool isDelivered = _notifier.SendInvitation(friendName, invitation);
            Contracts.InvitationResultCode invitationResultCode;

            if (isDelivered)
            {
                invitationResultCode = Contracts.InvitationResultCode.Sent;
            }
            else
            {
                invitationResultCode = Contracts.InvitationResultCode.FriendOffline;
            }

            return invitationResultCode;
        }
    }
}
