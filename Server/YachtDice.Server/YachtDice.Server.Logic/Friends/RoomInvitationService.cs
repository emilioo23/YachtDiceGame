using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Rooms;
using RoomInvite = YachtDice.Server.Data.RoomInvite;

namespace YachtDice.Server.Logic.Friends
{
    /// <summary>
    /// Rules to invite a friend to a room: only a player who is inside the room can invite, and only a friend.
    /// The invitations that reach a registered friend are saved, so the friend can see them later in a list.
    /// </summary>
    public class RoomInvitationService : IRoomInvitationService
    {
        private const int InvitationLifetimeHours = 24;
        private const int MaxReceivedInvitations = 20;

        private readonly IRoomQueries _roomQueries;
        private readonly IFriendLookup _friendLookup;
        private readonly IRoomInviteRepository _inviteRepository;

        /// <summary>
        /// Initializes a new instance of the <see cref="RoomInvitationService"/> class.
        /// </summary>
        /// <param name="roomQueries">The rooms, to know who is inside each one.</param>
        /// <param name="friendLookup">The friendships, to know who is a friend of whom.</param>
        /// <param name="inviteRepository">The repository where the invitations are saved.</param>
        public RoomInvitationService(
            IRoomQueries roomQueries,
            IFriendLookup friendLookup,
            IRoomInviteRepository inviteRepository)
        {
            _roomQueries = roomQueries
                ?? throw new ArgumentNullException(nameof(roomQueries),
                    LogMessages.RoomInvitationNullDependencyMessage);
            _friendLookup = friendLookup
                ?? throw new ArgumentNullException(nameof(friendLookup),
                    LogMessages.RoomInvitationNullDependencyMessage);
            _inviteRepository = inviteRepository
                ?? throw new ArgumentNullException(nameof(inviteRepository),
                    LogMessages.RoomInvitationNullDependencyMessage);
        }

        /// <summary>
        /// Checks whether the player can invite the friend to the room.
        /// </summary>
        /// <param name="sender">Room and identifier that the room gave to the player who invites.</param>
        /// <param name="friendName">Name of the friend to invite.</param>
        /// <returns>The outcome of the check and the name that the room shows for the player who invites.</returns>
        public InvitationCheckResult CheckInvitation(RoomMember sender, string friendName)
        {
            InvitationCheckResult result;

            if (_roomQueries.TryGetPlayer(sender, out RoomPlayer senderPlayer))
            {
                result = CheckFriendship(senderPlayer.DisplayName, friendName);
            }
            else
            {
                result = new InvitationCheckResult(InvitationCheckStatus.NotInRoom, string.Empty);
            }

            return result;
        }

        /// <summary>
        /// Saves an invitation that reached a friend, if both players have an account.
        /// </summary>
        /// <param name="senderName">Name of the player who invited.</param>
        /// <param name="friendName">Name of the friend who was invited.</param>
        /// <param name="roomCode">Code of the room.</param>
        public void SaveInvitation(string senderName, string friendName, string roomCode)
        {
            int senderId = _friendLookup.FindPlayerId(senderName);
            int friendId = _friendLookup.FindPlayerId(friendName);
            bool areRegistered = senderId != FriendshipService.NoPlayerId && friendId != FriendshipService.NoPlayerId;

            if (areRegistered)
            {
                _inviteRepository.Add(new RoomInvite
                {
                    InviterId = senderId,
                    InvitedId = friendId,
                    RoomCode = roomCode,
                    SendDate = DateTime.UtcNow
                });
            }
        }

        /// <summary>
        /// Gets the invitations that the player received in the last day, from the newest to the oldest.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The invitations, or an empty list if there is none.</returns>
        public List<ReceivedInvitation> GetReceivedInvitations(string displayName)
        {
            int playerId = _friendLookup.FindPlayerId(displayName);
            var invitations = new List<ReceivedInvitation>();

            if (playerId != FriendshipService.NoPlayerId)
            {
                DateTime since = DateTime.UtcNow.AddHours(-InvitationLifetimeHours);
                Func<ReceivedInvitation, bool> isRoomOpen = invitation => invitation.IsRoomOpen;

                invitations = _inviteRepository.FindReceived(playerId, since, MaxReceivedInvitations)
                    .Select(ToReceivedInvitation)
                    .Where(isRoomOpen)
                    .ToList();
            }

            return invitations;
        }

        /// <summary>
        /// Tells whether two players take part in the same game that is in progress.
        /// </summary>
        /// <param name="firstName">Name of one of the players.</param>
        /// <param name="secondName">Name of the other player.</param>
        /// <returns><c>true</c> if both play the same game now; a blank name gives <c>false</c>.</returns>
        public bool ArePlayingTogether(string firstName, string secondName)
        {
            return _roomQueries.ArePlayingTogether(firstName, secondName);
        }

        private ReceivedInvitation ToReceivedInvitation(RoomInviteRecord inviteRecord)
        {
            var invitation = new ReceivedInvitation
            {
                SenderName = inviteRecord.InviterName,
                RoomCode = inviteRecord.RoomCode,
                SentAt = inviteRecord.SendDate,
                IsRoomOpen = _roomQueries.TryGetHost(inviteRecord.RoomCode, out _)
            };

            return invitation;
        }

        private InvitationCheckResult CheckFriendship(string senderName, string friendName)
        {
            InvitationCheckStatus status = InvitationCheckStatus.NotFriends;

            if (_friendLookup.GetFriendNames(senderName).Contains(friendName, StringComparer.OrdinalIgnoreCase))
            {
                status = InvitationCheckStatus.Allowed;
            }

            return new InvitationCheckResult(status, senderName);
        }
    }
}
