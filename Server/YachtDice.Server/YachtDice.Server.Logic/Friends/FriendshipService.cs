using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Logic.Friends
{
    /// <summary>
    /// Rules of the relations between players: add friends, answer friend requests, list the friends of a player
    /// and block and unblock a player.
    /// </summary>
    public class FriendshipService : IFriendRequestService, IFriendQueries, IPlayerBlockService
    {
        /// <summary>
        /// Most friends that a player can have when the server does not configure another limit.
        /// </summary>
        public const int DefaultMaxFriends = 100;

        /// <summary>
        /// Most friend requests waiting for an answer when the server does not configure another limit.
        /// </summary>
        public const int DefaultMaxPendingRequests = 5;

        /// <summary>
        /// Identifier returned for a name that does not belong to any account.
        /// </summary>
        public const int NoPlayerId = 0;

        private const int RequestLifetimeDays = 7;

        private readonly IPlayerLookup _playerRepository;
        private readonly IFriendRepository _friendRepository;

        /// <summary>
        /// Initializes the service with the repositories it needs.
        /// </summary>
        /// <param name="playerRepository">Repository used to find the players.</param>
        /// <param name="friendRepository">Repository used to read and save the friendships.</param>
        public FriendshipService(IPlayerLookup playerRepository, IFriendRepository friendRepository)
        {
            _playerRepository = playerRepository
                ?? throw new ArgumentNullException(nameof(playerRepository),
                    LogMessages.FriendshipNullDependencyMessage);
            _friendRepository = friendRepository
                ?? throw new ArgumentNullException(nameof(friendRepository),
                    LogMessages.FriendshipNullDependencyMessage);
        }

        /// <summary>
        /// Gets or sets the most friends that a player can have. The server reads it from its configuration.
        /// </summary>
        public int MaxFriends { get; set; } = DefaultMaxFriends;

        /// <summary>
        /// Gets or sets the most friend requests that a player can have waiting for an answer at the same time.
        /// The server reads it from its configuration.
        /// </summary>
        public int MaxPendingRequests { get; set; } = DefaultMaxPendingRequests;

        /// <summary>
        /// Sends a friend request to the player who owns the username.
        /// </summary>
        /// <param name="displayName">Name of the player who sends the request.</param>
        /// <param name="targetUsername">Username of the player who will receive the request.</param>
        /// <returns>Outcome of the request and the name of the player who owns the username.</returns>
        public FriendRequestResult SendRequest(string displayName, string targetUsername)
        {
            var requestResult = new FriendRequestResult(FriendRequestStatus.InvalidUsername, string.Empty);

            ForgetExpiredRequests();

            if (!string.IsNullOrWhiteSpace(targetUsername))
            {
                Player requester = _playerRepository.FindByName(displayName).FirstOrDefault();
                Player targetPlayer = _playerRepository.FindByUsername(targetUsername.Trim()).FirstOrDefault();
                FriendRequestStatus status = ResolveRequest(requester, targetPlayer);

                requestResult = new FriendRequestResult(status, targetPlayer?.DisplayName ?? string.Empty);
            }

            return requestResult;
        }

        /// <summary>
        /// Accepts or rejects a friend request that the player received.
        /// </summary>
        /// <param name="displayName">Name of the player who answers the request.</param>
        /// <param name="requesterName">Name of the player who sent the request.</param>
        /// <param name="isAccepted">True to accept the request, false to reject it.</param>
        /// <returns>Outcome of the answer.</returns>
        public FriendActionStatus RespondToRequest(string displayName, string requesterName, bool isAccepted)
        {
            ForgetExpiredRequests();

            Player addressee = _playerRepository.FindByName(displayName).FirstOrDefault();
            Player requester = _playerRepository.FindByName(requesterName).FirstOrDefault();
            FriendActionStatus status = FriendActionStatus.PlayerNotFound;

            if (addressee != null && requester != null)
            {
                Func<Friendship, bool> isPendingFromRequester =
                    friendship => friendship.RequesterId == requester.Id
                    && friendship.Status == FriendshipStatus.Pending;
                Friendship pendingFriendship = _friendRepository.FindBetween(requester.Id, addressee.Id)
                    .FirstOrDefault(isPendingFromRequester);

                status = AnswerRequest(pendingFriendship, isAccepted);
            }

            return status;
        }

        /// <summary>
        /// Removes a friend from the list of the player.
        /// </summary>
        /// <param name="displayName">Name of the player who removes the friend.</param>
        /// <param name="friendName">Name of the friend to remove.</param>
        /// <returns>Outcome of the removal.</returns>
        public FriendActionStatus RemoveFriend(string displayName, string friendName)
        {
            Player player = _playerRepository.FindByName(displayName).FirstOrDefault();
            Player friend = _playerRepository.FindByName(friendName).FirstOrDefault();
            FriendActionStatus status = FriendActionStatus.PlayerNotFound;

            if (player != null && friend != null)
            {
                Func<Friendship, bool> isAccepted = candidate => candidate.Status == FriendshipStatus.Accepted;
                Friendship friendship = _friendRepository.FindBetween(player.Id, friend.Id)
                    .FirstOrDefault(isAccepted);

                status = DeleteFriendship(friendship);
            }

            return status;
        }

        /// <summary>
        /// Blocks another player: they stop being friends, a pending request between them is dropped and neither
        /// of them can send a request to the other again.
        /// </summary>
        /// <param name="displayName">Name of the player who blocks.</param>
        /// <param name="blockedName">Name of the player who is blocked.</param>
        /// <returns>Outcome of the block.</returns>
        public FriendActionStatus BlockPlayer(string displayName, string blockedName)
        {
            Player player = _playerRepository.FindByName(displayName).FirstOrDefault();
            Player blocked = _playerRepository.FindByName(blockedName).FirstOrDefault();
            FriendActionStatus status = FriendActionStatus.PlayerNotFound;

            if (player != null && blocked != null && player.Id == blocked.Id)
            {
                status = FriendActionStatus.InvalidTarget;
            }
            else if (player != null && blocked != null)
            {
                SaveBlock(player, blocked);
                status = FriendActionStatus.Success;
            }

            return status;
        }

        /// <summary>
        /// Removes a block that the player made. Only the player who blocked can remove it, and the two players
        /// do not become friends again: one of them has to send a new request.
        /// </summary>
        /// <param name="displayName">Name of the player who blocked.</param>
        /// <param name="blockedName">Name of the player who was blocked.</param>
        /// <returns>Outcome of the removal of the block.</returns>
        public FriendActionStatus UnblockPlayer(string displayName, string blockedName)
        {
            Player player = _playerRepository.FindByName(displayName).FirstOrDefault();
            Player blocked = _playerRepository.FindByName(blockedName).FirstOrDefault();
            FriendActionStatus status = FriendActionStatus.PlayerNotFound;

            if (player != null && blocked != null)
            {
                status = DeleteFriendship(FindBlockMadeBy(player, blocked));
            }

            return status;
        }

        /// <summary>
        /// Finds the identifier of the account that owns a name.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The identifier, or <see cref="FriendshipService.NoPlayerId"/> if the name has no account.</returns>
        public int FindPlayerId(string displayName)
        {
            int playerId = NoPlayerId;

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                Player player = _playerRepository.FindByName(displayName).FirstOrDefault();

                if (player != null)
                {
                    playerId = player.Id;
                }
            }

            return playerId;
        }

        /// <summary>
        /// Gets the username that other players use to send a friend request to the player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The username of the player, or an empty text if the player does not exist.</returns>
        public string GetUsername(string displayName)
        {
            Player player = _playerRepository.FindByName(displayName).FirstOrDefault();

            return player?.Username ?? string.Empty;
        }

        /// <summary>
        /// Gets the names of the friends of the player.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The names of the friends, or an empty list if the player has none.</returns>
        public List<string> GetFriendNames(string displayName)
        {
            var friendNames = new List<string>();
            Player player = _playerRepository.FindByName(displayName).FirstOrDefault();

            if (player != null)
            {
                friendNames = ToNames(_friendRepository.FindFriends(player.Id));
            }

            return friendNames;
        }

        /// <summary>
        /// Gets the names of the players who sent a friend request that the player has not answered.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The names of the players who sent a request, or an empty list if there is none.</returns>
        public List<string> GetRequesterNames(string displayName)
        {
            ForgetExpiredRequests();

            var requesterNames = new List<string>();
            Player player = _playerRepository.FindByName(displayName).FirstOrDefault();

            if (player != null)
            {
                requesterNames = ToNames(_friendRepository.FindPendingRequesters(player.Id));
            }

            return requesterNames;
        }

        /// <summary>
        /// Gets the names of the players that the player blocked.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The names of the blocked players, or an empty list if there is none.</returns>
        public List<string> GetBlockedNames(string displayName)
        {
            var blockedNames = new List<string>();
            Player player = _playerRepository.FindByName(displayName).FirstOrDefault();

            if (player != null)
            {
                blockedNames = ToNames(_friendRepository.FindBlockedBy(player.Id));
            }

            return blockedNames;
        }

        /// <summary>
        /// Gets the friends of the player with the avatar that each one shows.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The avatar of each friend by name, or an empty dictionary if the player has none.</returns>
        public Dictionary<string, int> GetFriendAvatars(string displayName)
        {
            var avatars = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Player player = _playerRepository.FindByName(displayName).FirstOrDefault();

            if (player != null)
            {
                foreach (Player friend in _friendRepository.FindFriends(player.Id))
                {
                    avatars[friend.DisplayName] = friend.AvatarId;
                }
            }

            return avatars;
        }

        private static List<string> ToNames(List<Player> players)
        {
            Func<string, bool> hasName = playerName => !string.IsNullOrWhiteSpace(playerName);
            List<string> playerNames = players
                .Select(player => player.DisplayName)
                .Where(hasName)
                .OrderBy(playerName => playerName)
                .ToList();

            return playerNames;
        }

        private FriendRequestStatus ResolveRequest(Player requester, Player targetPlayer)
        {
            FriendRequestStatus status;

            if (requester == null)
            {
                status = FriendRequestStatus.PlayerNotFound;
            }
            else if (targetPlayer == null)
            {
                status = FriendRequestStatus.UsernameNotFound;
            }
            else if (targetPlayer.Id == requester.Id)
            {
                status = FriendRequestStatus.SelfRequest;
            }
            else
            {
                status = CreateRequest(requester, targetPlayer);
            }

            return status;
        }

        private FriendRequestStatus CreateRequest(Player requester, Player targetPlayer)
        {
            Friendship existingFriendship = _friendRepository
                .FindBetween(requester.Id, targetPlayer.Id)
                .FirstOrDefault();
            FriendRequestStatus status;

            if (existingFriendship == null)
            {
                status = AddRequestIfAllowed(requester, targetPlayer);
            }
            else if (existingFriendship.Status == FriendshipStatus.Blocked)
            {
                status = FriendRequestStatus.Blocked;
            }
            else if (existingFriendship.Status == FriendshipStatus.Accepted)
            {
                status = FriendRequestStatus.AlreadyFriends;
            }
            else if (existingFriendship.RequesterId == requester.Id)
            {
                status = FriendRequestStatus.AlreadyRequested;
            }
            else
            {
                status = FriendRequestStatus.RequestAlreadyReceived;
            }

            return status;
        }

        private FriendRequestStatus AddRequestIfAllowed(Player requester, Player targetPlayer)
        {
            FriendRequestStatus status;

            if (_friendRepository.CountPendingSent(requester.Id) >= MaxPendingRequests)
            {
                status = FriendRequestStatus.TooManyPendingRequests;
            }
            else if (HasMaxFriends(requester.Id) || HasMaxFriends(targetPlayer.Id))
            {
                status = FriendRequestStatus.FriendLimitReached;
            }
            else
            {
                var pendingFriendship = new Friendship
                {
                    RequesterId = requester.Id,
                    AddresseeId = targetPlayer.Id,
                    Status = FriendshipStatus.Pending,
                    CreateDate = DateTime.UtcNow
                };

                _friendRepository.Add(pendingFriendship);
                status = FriendRequestStatus.RequestSent;
            }

            return status;
        }

        private bool HasEitherMaxFriends(Friendship pendingFriendship)
        {
            return HasMaxFriends(pendingFriendship.RequesterId) || HasMaxFriends(pendingFriendship.AddresseeId);
        }

        private bool HasMaxFriends(int playerId)
        {
            return _friendRepository.CountFriends(playerId) >= MaxFriends;
        }

        private FriendActionStatus AnswerRequest(Friendship pendingFriendship, bool isAccepted)
        {
            FriendActionStatus status = FriendActionStatus.RelationNotFound;

            bool isAcceptedRequest = pendingFriendship != null && isAccepted;
            bool isOverLimit = isAcceptedRequest && HasEitherMaxFriends(pendingFriendship);

            if (isOverLimit)
            {
                status = FriendActionStatus.FriendLimitReached;
            }
            else if (isAcceptedRequest)
            {
                pendingFriendship.Status = FriendshipStatus.Accepted;
                _friendRepository.UpdateStatus(pendingFriendship);
                status = FriendActionStatus.Success;
            }
            else if (pendingFriendship != null)
            {
                _friendRepository.Remove(pendingFriendship);
                status = FriendActionStatus.Success;
            }

            return status;
        }

        private void ForgetExpiredRequests()
        {
            _friendRepository.RemoveExpiredRequests(DateTime.UtcNow.AddDays(-RequestLifetimeDays));
        }

        private void SaveBlock(Player player, Player blocked)
        {
            Friendship existingFriendship = _friendRepository.FindBetween(player.Id, blocked.Id).FirstOrDefault();
            bool isAlreadyBlocked = existingFriendship != null && existingFriendship.Status == FriendshipStatus.Blocked;

            if (existingFriendship != null && !isAlreadyBlocked)
            {
                _friendRepository.Remove(existingFriendship);
            }

            if (!isAlreadyBlocked)
            {
                _friendRepository.Add(new Friendship
                {
                    RequesterId = player.Id,
                    AddresseeId = blocked.Id,
                    Status = FriendshipStatus.Blocked
                });
            }
        }

        private Friendship FindBlockMadeBy(Player player, Player blocked)
        {
            Func<Friendship, bool> isBlockMadeByPlayer =
                friendship => friendship.Status == FriendshipStatus.Blocked && friendship.RequesterId == player.Id;

            return _friendRepository.FindBetween(player.Id, blocked.Id).FirstOrDefault(isBlockMadeByPlayer);
        }

        private FriendActionStatus DeleteFriendship(Friendship friendship)
        {
            FriendActionStatus status = FriendActionStatus.RelationNotFound;

            if (friendship != null)
            {
                _friendRepository.Remove(friendship);
                status = FriendActionStatus.Success;
            }

            return status;
        }
    }
}
