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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
        public bool ArePlayingTogether(string firstName, string secondName)
        {
            return _roomQueries.ArePlayingTogether(firstName, secondName);
        }

        private ReceivedInvitation ToReceivedInvitation(RoomInviteRecord record)
        {
            var invitation = new ReceivedInvitation
            {
                SenderName = record.InviterName,
                RoomCode = record.RoomCode,
                SentAt = record.SendDate,
                IsRoomOpen = _roomQueries.TryGetHost(record.RoomCode, out _)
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
