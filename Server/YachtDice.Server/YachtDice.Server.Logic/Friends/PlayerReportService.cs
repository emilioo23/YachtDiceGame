using System;
using System.Globalization;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Moderation;

namespace YachtDice.Server.Logic.Friends
{
    /// <summary>
    /// Rules to report a player who behaved badly in a game. A player reported by three different players in one
    /// day cannot log in for a day.
    /// </summary>
    public class PlayerReportService : IPlayerReportService
    {
        private const int ReportWindowHours = 24;
        private const int MaxReportCommentLength = 300;
        private const int NoGameId = 0;
        private const int ReportersForSuspension = 3;
        private const int SuspensionHours = 24;

        private readonly AppLogger _logger = new AppLogger(typeof(PlayerReportService));
        private readonly IPlayerLockRepository _playerRepository;
        private readonly IPlayerReportRepository _reportRepository;

        /// <summary>
        /// Initializes the service with the repositories it needs.
        /// </summary>
        /// <param name="playerRepository">Repository used to find the players and to suspend an account.</param>
        /// <param name="reportRepository">Repository used to save the reports between players.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PlayerReportService(IPlayerLockRepository playerRepository, IPlayerReportRepository reportRepository)
        {
            _playerRepository = playerRepository
                ?? throw new ArgumentNullException(nameof(playerRepository),
                    LogMessages.PlayerReportNullDependencyMessage);
            _reportRepository = reportRepository
                ?? throw new ArgumentNullException(nameof(reportRepository),
                    LogMessages.PlayerReportNullDependencyMessage);
        }

        /// <summary>
        /// Saves a report about another player. A player can only report someone who finished a game with them in
        /// the last day or who plays the same game now, and only once a day for the same player. When it is the
        /// report that suspends the player, the outcome says so.
        /// </summary>
        /// <param name="displayName">Name of the player who reports.</param>
        /// <param name="details">Name of the player who is reported, the reason and an optional comment.</param>
        /// <returns>Outcome of the report.</returns>
        /// <exception cref="ArgumentNullException">The details are null.</exception>
        public ReportStatus ReportPlayer(string displayName, ReportDetails details)
        {
            if (details == null)
            {
                throw new ArgumentNullException(nameof(details), LogMessages.FriendshipNullReportMessage);
            }

            Player reporter = _playerRepository.FindByName(displayName).FirstOrDefault();
            Player reported = null;
            ReportStatus status = ReportStatus.PlayerNotFound;

            if (!string.IsNullOrWhiteSpace(details.ReportedName))
            {
                reported = _playerRepository.FindByName(details.ReportedName.Trim()).FirstOrDefault();
            }

            if (reporter != null && reported != null)
            {
                status = SaveReportIfAllowed(reporter, reported, details);
            }

            return status;
        }

        private ReportStatus SaveReportIfAllowed(Player reporter, Player reported, ReportDetails details)
        {
            string comment = TextSpacing.Collapse(details.Comment ?? string.Empty);
            ReportStatus status;

            if (reporter.Id == reported.Id)
            {
                status = ReportStatus.CannotReportSelf;
            }
            else if (comment.Length > MaxReportCommentLength)
            {
                status = ReportStatus.InvalidComment;
            }
            else if (_reportRepository.HasReportSince(reporter.Id, reported.Id, FindReportWindowStart()))
            {
                status = ReportStatus.AlreadyReported;
            }
            else
            {
                status = SaveSharedGameReport(reporter, reported, details);
            }

            return status;
        }

        private ReportStatus SaveSharedGameReport(Player reporter, Player reported, ReportDetails details)
        {
            DateTime since = FindReportWindowStart();
            int gameId = _reportRepository.FindLastSharedGameId(reporter.Id, reported.Id, since);
            ReportStatus status = ReportStatus.NoRecentGame;

            if (gameId != NoGameId || details.IsDuringGame)
            {
                PlayerReport report = CreateReport(reporter, reported, details);

                if (gameId != NoGameId)
                {
                    report.GameId = gameId;
                }

                _reportRepository.Add(report);
                _logger.Info(string.Format(
                    CultureInfo.InvariantCulture,
                    LogMessages.ReportSentLogFormat,
                    reporter.Id,
                    reported.Id));
                status = ReportStatus.Sent;

                if (SuspendIfReportedByMany(reported.Id, since))
                {
                    status = ReportStatus.SentAndSuspended;
                }
            }

            return status;
        }

        private static DateTime FindReportWindowStart()
        {
            return DateTime.UtcNow.AddHours(-ReportWindowHours);
        }

        private bool SuspendIfReportedByMany(int reportedId, DateTime since)
        {
            bool isSuspended = _reportRepository.CountReportersSince(reportedId, since) >= ReportersForSuspension;

            if (isSuspended)
            {
                DateTime suspendedUntil = DateTime.UtcNow.AddHours(SuspensionHours);
                _playerRepository.SaveLock(reportedId, LoginLock.Reported.ToString(), suspendedUntil);
                _logger.Warning(string.Format(CultureInfo.InvariantCulture, LogMessages.SuspendedLogFormat,
                    reportedId));
            }

            return isSuspended;
        }

        private static PlayerReport CreateReport(Player reporter, Player reported, ReportDetails details)
        {
            string comment = TextSpacing.Collapse(details.Comment ?? string.Empty);
            var report = new PlayerReport
            {
                ReporterId = reporter.Id,
                ReportedId = reported.Id,
                Reason = details.Reason.ToString(),
                Comment = string.IsNullOrEmpty(comment) ? null : comment,
                ReportDate = DateTime.UtcNow
            };

            return report;
        }
    }
}
