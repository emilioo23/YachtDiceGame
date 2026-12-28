using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Lets the host expel a player or give the room to another one, and saves and shows the expulsions.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class RoomModerationService : ServiceBase, Contracts.IRoomModerationService
    {
        private readonly RoomModerator _moderator;
        private readonly LogicRooms.IKickHistoryService _kickHistoryService;

        /// <summary>
        /// Initializes a new instance of the RoomModerationService class.
        /// </summary>
        /// <param name="moderator">Applies the decision of the host and tells the players of the room.</param>
        /// <param name="kickHistoryService">The history where the expulsions are saved.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomModerationService(
            RoomModerator moderator,
            LogicRooms.IKickHistoryService kickHistoryService,
            SessionAccess access)
            : base(access)
        {
            _moderator = moderator
                ?? throw new ArgumentNullException(nameof(moderator), LogMessages.RoomModerationNullDependencyMessage);
            _kickHistoryService = kickHistoryService
                ?? throw new ArgumentNullException(nameof(kickHistoryService),
                    LogMessages.RoomModerationNullDependencyMessage);
        }

        /// <summary>
        /// Takes another player out of the room and tells everyone. Only the host can do it, also during the
        /// game. The expelled player cannot come back. The expulsion is written in the log of the server.
        /// </summary>
        /// <param name="host">Room and identifier of the host who expels the player.</param>
        /// <param name="targetPlayerId">Identifier of the player to expel.</param>
        /// <returns>Outcome of the expulsion.</returns>
        public Contracts.RoomResultCode KickPlayer(Contracts.RoomMember host, string targetPlayerId)
        {
            LogicRooms.RoomMember member = Mapping.RoomMapper.ToLogic(host);
            Contracts.RoomResultCode result = Execute(host, () => ProcessKick(member, targetPlayerId));

            return result;
        }

        /// <summary>
        /// Makes another player of the room the host and tells everyone. Only the current host can do it.
        /// </summary>
        /// <param name="host">Room and identifier of the current host.</param>
        /// <param name="newHostId">Identifier of the player who becomes the host.</param>
        /// <returns>Outcome of the change.</returns>
        public Contracts.RoomResultCode TransferHost(Contracts.RoomMember host, string newHostId)
        {
            LogicRooms.RoomMember member = Mapping.RoomMapper.ToLogic(host);
            Contracts.RoomResultCode result = Execute(host, () => ProcessHostTransfer(member, newHostId));

            return result;
        }

        /// <summary>
        /// Gets the latest expulsions where the player was the host or the expelled player.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The expulsions from the newest to the oldest, or an empty list if there is none.</returns>
        public List<Contracts.KickHistoryEntry> GetKickHistory(string sessionToken)
        {
            List<Contracts.KickHistoryEntry> history =
                ExecuteForPlayer(sessionToken, playerName => ProcessKickHistory(playerName));

            return history;
        }

        private Contracts.RoomResultCode ProcessKick(LogicRooms.RoomMember member, string targetPlayerId)
        {
            var expelled = new LogicRooms.RoomMember(member.RoomCode, targetPlayerId);
            bool isComputer = _moderator.IsComputer(expelled);
            string hostName = _moderator.ReadDisplayName(member);
            string targetName = _moderator.ReadDisplayName(expelled);
            LogicRooms.RoomResult result = _moderator.Kick(member, targetPlayerId);

            if (result.Status == LogicRooms.RoomStatus.Success && !isComputer)
            {
                LogInfo(string.Format(CultureInfo.InvariantCulture, LogMessages.KickLogFormat, result.Room.Id));
                _kickHistoryService.Record(member.RoomCode, hostName, targetName);
            }

            return Mapping.RoomMapper.ToResultCode(result.Status);
        }

        private Contracts.RoomResultCode ProcessHostTransfer(LogicRooms.RoomMember member, string newHostId)
        {
            LogicRooms.RoomResult result = _moderator.TransferHost(member, newHostId);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                LogInfo(string.Format(CultureInfo.InvariantCulture, LogMessages.NewHostLogFormat, result.Room.Id));
            }

            return Mapping.RoomMapper.ToResultCode(result.Status);
        }

        private List<Contracts.KickHistoryEntry> ProcessKickHistory(string displayName)
        {
            Func<LogicRooms.KickHistoryEntry, Contracts.KickHistoryEntry> toContract = kickHistoryEntry =>
                new Contracts.KickHistoryEntry
                {
                    HostName = kickHistoryEntry.HostName,
                    TargetName = kickHistoryEntry.TargetName,
                    RoomCode = kickHistoryEntry.RoomCode,
                    Date = kickHistoryEntry.Date
                };

            return _kickHistoryService.GetHistory(displayName).Select(toContract).ToList();
        }
    }
}
