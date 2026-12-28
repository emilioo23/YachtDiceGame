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
    /// Manages the players that each player blocked.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class BlockService : ServiceBase, Contracts.IBlockService
    {
        private readonly LogicFriends.IPlayerBlockService _blockService;
        private readonly IPlayerNotifier _notifier;

        /// <summary>
        /// Initializes a new instance of the BlockService class.
        /// </summary>
        /// <param name="blockService">The service that applies the rules of the blocks.</param>
        /// <param name="notifier">The component that warns the players who are online.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public BlockService(
            LogicFriends.IPlayerBlockService blockService,
            IPlayerNotifier notifier,
            SessionAccess access)
            : base(access)
        {
            _blockService = blockService
                ?? throw new ArgumentNullException(nameof(blockService), LogMessages.BlockNullDependencyMessage);
            _notifier = notifier
                ?? throw new ArgumentNullException(nameof(notifier), LogMessages.BlockNullDependencyMessage);
        }

        /// <summary>
        /// Blocks another player and updates the friend list of the blocked player if they were friends.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="blockedName">Name of the player who is blocked.</param>
        /// <returns>Outcome of the block.</returns>
        public Contracts.FriendActionResultCode BlockPlayer(string sessionToken, string blockedName)
        {
            Contracts.FriendActionResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessBlock(playerName, blockedName));

            return result;
        }

        /// <summary>
        /// Removes a block that the player made. The two players do not become friends again.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="blockedName">Name of the player who was blocked.</param>
        /// <returns>Outcome of the removal of the block.</returns>
        public Contracts.FriendActionResultCode UnblockPlayer(string sessionToken, string blockedName)
        {
            Contracts.FriendActionResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessUnblock(playerName, blockedName));

            return result;
        }

        /// <summary>
        /// Gets the names of the players that the player blocked.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The names of the blocked players, or an empty list if there is none.</returns>
        public List<string> GetBlockedPlayers(string sessionToken)
        {
            List<string> blockedNames =
                ExecuteForPlayer(sessionToken, playerName => _blockService.GetBlockedNames(playerName));

            return blockedNames;
        }

        private Contracts.FriendActionResultCode ProcessBlock(string displayName, string blockedName)
        {
            LogicFriends.FriendActionStatus status = _blockService.BlockPlayer(displayName, blockedName);

            if (status == LogicFriends.FriendActionStatus.Success)
            {
                _notifier.SendEvent(blockedName, displayName, PresenceContracts.PresenceEventType.FriendRemoved);
            }

            return Mapping.EnumMapper.Map<LogicFriends.FriendActionStatus, Contracts.FriendActionResultCode>(status);
        }

        private Contracts.FriendActionResultCode ProcessUnblock(string displayName, string blockedName)
        {
            LogicFriends.FriendActionStatus status = _blockService.UnblockPlayer(displayName, blockedName);

            return Mapping.EnumMapper.Map<LogicFriends.FriendActionStatus, Contracts.FriendActionResultCode>(status);
        }
    }
}
