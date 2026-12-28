using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Friends
{
    using Contracts = YachtDice.Server.Contracts.Friends;
    using LogicFriends = YachtDice.Server.Logic.Friends;

    /// <summary>
    /// Receives the reports between players and ends the session of a player who gets suspended.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class ReportService : ServiceBase, Contracts.IReportService
    {
        private readonly LogicFriends.IPlayerReportService _reportService;
        private readonly LogicFriends.IRoomInvitationService _invitationService;

        /// <summary>
        /// Initializes a new instance of the ReportService class.
        /// </summary>
        /// <param name="reportService">The service that applies the rules of the reports.</param>
        /// <param name="invitationService">The service that tells whether two players share a game in progress.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public ReportService(
            LogicFriends.IPlayerReportService reportService,
            LogicFriends.IRoomInvitationService invitationService,
            SessionAccess access)
            : base(access)
        {
            _reportService = reportService
                ?? throw new ArgumentNullException(nameof(reportService), LogMessages.ReportNullDependencyMessage);
            _invitationService = invitationService
                ?? throw new ArgumentNullException(nameof(invitationService), LogMessages.ReportNullDependencyMessage);
        }

        /// <summary>
        /// Reports another player who finished a game with the player in the last day or who plays the same game
        /// now. If the report suspends the reported player, the sessions of that player end, so they cannot keep
        /// using the server.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player who reports.</param>
        /// <param name="report">Name of the player who is reported, the reason and an optional comment.</param>
        /// <returns>Outcome of the report.</returns>
        public Contracts.ReportResultCode ReportPlayer(string sessionToken, Contracts.PlayerReport report)
        {
            Contracts.ReportResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessReport(playerName, report));

            return result;
        }

        private Contracts.ReportResultCode ProcessReport(string displayName, Contracts.PlayerReport report)
        {
            var details = new LogicFriends.ReportDetails
            {
                ReportedName = report?.ReportedName,
                Reason = Mapping.EnumMapper.Map<Contracts.ReportReason, LogicFriends.ReportReason>(
                    report?.Reason ?? Contracts.ReportReason.Other),
                Comment = report?.Comment,
                IsDuringGame = _invitationService.ArePlayingTogether(displayName, report?.ReportedName)
            };

            LogicFriends.ReportStatus status = _reportService.ReportPlayer(displayName, details);

            if (status == LogicFriends.ReportStatus.SentAndSuspended)
            {
                Sessions.EndFor(details.ReportedName.Trim());
                status = LogicFriends.ReportStatus.Sent;
            }

            return Mapping.EnumMapper.Map<LogicFriends.ReportStatus, Contracts.ReportResultCode>(status);
        }
    }
}
