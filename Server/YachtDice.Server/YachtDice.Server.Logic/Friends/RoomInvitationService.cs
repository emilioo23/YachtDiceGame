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
    public class RoomInvitationService
    {
        private const int InvitationLifetimeHours = 24;
        private const int MaxReceivedInvitations = 20;

        private readonly RoomManager _roomManager;
        private readonly IFriendshipService _friendshipService;
        private readonly IRoomInviteRepository _inviteRepository;

        /// <summary>
        /// Initializes a new instance of the <see cref="RoomInvitationService"/> class.
        /// </summary>
        /// <param name="roomManager">The rooms, to know who is inside each one.</param>
        /// <param name="friendshipService">The friendships, to know who is a friend of whom.</param>
        /// <param name="inviteRepository">The repository where the invitations are saved.</param>
        public RoomInvitationService(
            RoomManager roomManager,
            IFriendshipService friendshipService,
            IRoomInviteRepository inviteRepository)
        {
            _roomManager = roomManager
                ?? throw new ArgumentNullException(nameof(roomManager),
                    LogMessages.RoomInvitationNullDependencyMessage);
            _friendshipService = friendshipService
                ?? throw new ArgumentNullException(nameof(friendshipService),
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
        public InvitationResult CheckInvitation(RoomMember sender, string friendName)
        {
            InvitationResult result;

            if (_roomManager.TryGetPlayer(sender, out RoomPlayer senderPlayer))
            {
                result = CheckFriendship(senderPlayer.DisplayName, friendName);
            }
            else
            {
                result = new InvitationResult(InvitationStatus.NotInRoom, string.Empty);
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
            int senderId = _friendshipService.FindPlayerId(senderName);
            int friendId = _friendshipService.FindPlayerId(friendName);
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
            int playerId = _friendshipService.FindPlayerId(displayName);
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
            return _roomManager.ArePlayingTogether(firstName, secondName);
        }

        private ReceivedInvitation ToReceivedInvitation(RoomInviteRecord record)
        {
            return new ReceivedInvitation
            {
                SenderName = record.InviterName,
                RoomCode = record.RoomCode,
                SentAt = record.SendDate,
                IsRoomOpen = _roomManager.TryGetHost(record.RoomCode, out _)
            };
        }

        private InvitationResult CheckFriendship(string senderName, string friendName)
        {
            InvitationStatus status = InvitationStatus.NotFriends;

            if (_friendshipService.GetFriendNames(senderName).Contains(friendName, StringComparer.OrdinalIgnoreCase))
            {
                status = InvitationStatus.Allowed;
            }

            return new InvitationResult(status, senderName);
        }
    }
}
