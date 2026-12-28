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
    using PresenceContracts = YachtDice.Server.Contracts.Presence;

    /// <summary>
    /// Manages the friend requests of the players: sends, answers, removals and the list of the waiting ones.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class FriendService : ServiceBase, Contracts.IFriendService
    {
        private readonly LogicFriends.IFriendRequestService _requestService;
        private readonly IPlayerNotifier _notifier;

        /// <summary>
        /// Initializes a new instance of the FriendService class.
        /// </summary>
        /// <param name="requestService">The service that applies the rules of the friend requests.</param>
        /// <param name="notifier">The component that warns the players who are online.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public FriendService(
            LogicFriends.IFriendRequestService requestService,
            IPlayerNotifier notifier,
            SessionAccess access)
            : base(access)
        {
            _requestService = requestService
                ?? throw new ArgumentNullException(nameof(requestService), LogMessages.FriendNullDependencyMessage);
            _notifier = notifier
                ?? throw new ArgumentNullException(nameof(notifier), LogMessages.FriendNullDependencyMessage);
        }

        /// <summary>
        /// Sends a friend request to the player who owns the username.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="targetUsername">Username of the player who will receive the request.</param>
        /// <returns>Outcome of the request.</returns>
        public Contracts.FriendRequestResultCode SendFriendRequest(string sessionToken, string targetUsername)
        {
            Contracts.FriendRequestResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessRequest(playerName, targetUsername));

            return result;
        }

        /// <summary>
        /// Accepts or rejects a friend request that the player received.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="answer">Name of the player who sent the request and whether it is accepted.</param>
        /// <returns>Outcome of the answer.</returns>
        public Contracts.FriendActionResultCode RespondToFriendRequest(
            string sessionToken,
            Contracts.FriendRequestAnswer answer)
        {
            Contracts.FriendActionResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessResponse(playerName, answer));

            return result;
        }

        /// <summary>
        /// Removes a friend from the list of the player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="friendName">Name of the friend to remove.</param>
        /// <returns>Outcome of the removal.</returns>
        public Contracts.FriendActionResultCode RemoveFriend(string sessionToken, string friendName)
        {
            Contracts.FriendActionResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessRemoval(playerName, friendName));

            return result;
        }

        /// <summary>
        /// Gets the names of the players who sent a friend request that the player has not answered.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The names of the players who sent a request, or an empty list if there is none.</returns>
        public List<string> GetFriendRequests(string sessionToken)
        {
            List<string> requesterNames = ExecuteForPlayer(sessionToken, _requestService.GetRequesterNames);

            return requesterNames;
        }

        private Contracts.FriendRequestResultCode ProcessRequest(string displayName, string targetUsername)
        {
            LogicFriends.FriendRequestResult result = _requestService.SendRequest(displayName, targetUsername);

            if (result.Status == LogicFriends.FriendRequestStatus.RequestSent)
            {
                _notifier.SendEvent(
                    result.FriendName,
                    displayName,
                    PresenceContracts.PresenceEventType.FriendRequestReceived);
            }

            return Mapping.EnumMapper.Map<LogicFriends.FriendRequestStatus, Contracts.FriendRequestResultCode>(
                result.Status);
        }

        private Contracts.FriendActionResultCode ProcessResponse(
            string displayName,
            Contracts.FriendRequestAnswer answer)
        {
            LogicFriends.FriendActionStatus status =
                _requestService.RespondToRequest(displayName, answer.RequesterName, answer.IsAccepted);

            if (status == LogicFriends.FriendActionStatus.Success && answer.IsAccepted)
            {
                _notifier.SendEvent(
                    answer.RequesterName,
                    displayName,
                    PresenceContracts.PresenceEventType.FriendRequestAccepted);
            }

            return Mapping.EnumMapper.Map<LogicFriends.FriendActionStatus, Contracts.FriendActionResultCode>(status);
        }

        private Contracts.FriendActionResultCode ProcessRemoval(string displayName, string friendName)
        {
            LogicFriends.FriendActionStatus status = _requestService.RemoveFriend(displayName, friendName);

            if (status == LogicFriends.FriendActionStatus.Success)
            {
                _notifier.SendEvent(friendName, displayName, PresenceContracts.PresenceEventType.FriendRemoved);
            }

            return Mapping.EnumMapper.Map<LogicFriends.FriendActionStatus, Contracts.FriendActionResultCode>(status);
        }
    }
}
