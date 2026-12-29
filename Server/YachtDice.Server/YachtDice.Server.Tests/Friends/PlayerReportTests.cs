using System;
using System.Linq;
using Xunit;
using YachtDice.Server.Data;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Logic.Friends;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Friends
{
    /// <summary>
    /// Rules to report a player: only someone who finished a game with the player in the last day, once a day,
    /// never oneself, and with a short comment.
    /// </summary>
    public class PlayerReportTests
    {
        private const int ReporterId = 1;
        private const int ReportedId = 2;
        private const int StrangerId = 3;
        private const int GameId = 50;
        private const string ReporterName = "gabriel";
        private const string ReportedName = "emilio";
        private const string StrangerName = "carlos";
        private const string UnknownName = "ramiro_lopez";
        private const string Comment = "  Insulto a todos en el chat.  ";
        private const string TrimmedComment = "Insulto a todos en el chat.";
        private const int TooLongCommentLength = 301;
        private const char CommentCharacter = 'a';
        private const int TwoDaysAgo = -2;
        private const int ThreeDaysAgo = -3;
        private const int SecondReporterId = 4;
        private const int ThirdReporterId = 5;
        private const string SecondReporterName = "DanielPL";
        private const string ThirdReporterName = "SofiaR";

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly InMemoryPlayerReportRepository _reports = new InMemoryPlayerReportRepository();
        private readonly PlayerReportService _service;

        /// <summary>
        /// Prepares three registered players; the first two finished a game together just now.
        /// </summary>
        public PlayerReportTests()
        {
            _players.Add(new Player { Id = ReporterId, Username = ReporterName, DisplayName = ReporterName });
            _players.Add(new Player { Id = ReportedId, Username = ReportedName, DisplayName = ReportedName });
            _players.Add(new Player { Id = StrangerId, Username = StrangerName, DisplayName = StrangerName });
            _reports.AddGame(CreateGame(DateTime.UtcNow));
            _service = new PlayerReportService(_players, _reports);
        }

        [Fact]
        public void Constructor_NullReportRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new PlayerReportService(_players, null));
        }

        [Fact]
        public void ReportPlayer_NullDetails_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _service.ReportPlayer(ReporterName, null));
        }

        [Fact]
        public void ReportPlayer_OpponentOfARecentGame_ReturnsSent()
        {
            ReportStatus statusResult = _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));

            Assert.Equal(ReportStatus.Sent, statusResult);
        }

        [Fact]
        public void ReportPlayer_OpponentOfARecentGame_SavesTheReportWithTheGame()
        {
            var reportExpected = new
            {
                ReporterId,
                ReportedId,
                GameId = (int?)GameId,
                Reason = ReportReason.OffensiveLanguage.ToString(),
                Comment = TrimmedComment
            };

            _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));

            PlayerReport reportResult = _reports.Reports.Single();

            Assert.Equivalent(reportExpected, reportResult);
        }

        [Fact]
        public void ReportPlayer_PlayerOfAGameInProgress_ReturnsSent()
        {
            ReportDetails details = CreateDetails(StrangerName);
            details.IsDuringGame = true;

            ReportStatus statusResult = _service.ReportPlayer(ReporterName, details);

            Assert.Equal(ReportStatus.Sent, statusResult);
        }

        [Fact]
        public void ReportPlayer_PlayerOfAGameInProgress_SavesTheReportWithoutAGame()
        {
            ReportDetails details = CreateDetails(StrangerName);
            details.IsDuringGame = true;

            _service.ReportPlayer(ReporterName, details);

            Assert.Null(_reports.Reports.Single().GameId);
        }

        [Fact]
        public void ReportPlayer_SamePlayerTwiceInADay_ReturnsAlreadyReported()
        {
            _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));

            ReportStatus statusResult = _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));

            Assert.Equal(ReportStatus.AlreadyReported, statusResult);
        }

        [Fact]
        public void ReportPlayer_PlayerWithoutARecentGame_ReturnsNoRecentGame()
        {
            ReportStatus statusResult = _service.ReportPlayer(ReporterName, CreateDetails(StrangerName));

            Assert.Equal(ReportStatus.NoRecentGame, statusResult);
        }

        [Fact]
        public void ReportPlayer_GameOfTwoDaysAgo_ReturnsNoRecentGame()
        {
            var oldGameReports = new InMemoryPlayerReportRepository();
            oldGameReports.AddGame(CreateGame(DateTime.UtcNow.AddDays(TwoDaysAgo)));
            var service = new PlayerReportService(_players, oldGameReports);

            ReportStatus statusResult = service.ReportPlayer(ReporterName, CreateDetails(ReportedName));

            Assert.Equal(ReportStatus.NoRecentGame, statusResult);
        }

        [Fact]
        public void ReportPlayer_Oneself_ReturnsCannotReportSelf()
        {
            ReportStatus statusResult = _service.ReportPlayer(ReporterName, CreateDetails(ReporterName));

            Assert.Equal(ReportStatus.CannotReportSelf, statusResult);
        }

        [Fact]
        public void ReportPlayer_UnknownPlayer_ReturnsPlayerNotFound()
        {
            ReportStatus statusResult = _service.ReportPlayer(ReporterName, CreateDetails(UnknownName));

            Assert.Equal(ReportStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void ReportPlayer_TooLongComment_ReturnsInvalidComment()
        {
            ReportDetails details = CreateDetails(ReportedName);
            details.Comment = new string(CommentCharacter, TooLongCommentLength);

            ReportStatus statusResult = _service.ReportPlayer(ReporterName, details);

            Assert.Equal(ReportStatus.InvalidComment, statusResult);
        }

        [Fact]
        public void ReportPlayer_ThirdDifferentReporterInADay_SuspendsTheReportedPlayer()
        {
            AddReporterWithGame(SecondReporterId, SecondReporterName);
            AddReporterWithGame(ThirdReporterId, ThirdReporterName);
            _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));
            _service.ReportPlayer(SecondReporterName, CreateDetails(ReportedName));

            _service.ReportPlayer(ThirdReporterName, CreateDetails(ReportedName));

            Assert.Equal(LoginLock.Reported.ToString(), _players.FindLocks(ReportedId).Single().LockType);
        }

        [Fact]
        public void ReportPlayer_ThirdDifferentReporterInADay_ReturnsSentAndSuspended()
        {
            AddReporterWithGame(SecondReporterId, SecondReporterName);
            AddReporterWithGame(ThirdReporterId, ThirdReporterName);
            _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));
            _service.ReportPlayer(SecondReporterName, CreateDetails(ReportedName));

            ReportStatus statusResult = _service.ReportPlayer(ThirdReporterName, CreateDetails(ReportedName));

            Assert.Equal(ReportStatus.SentAndSuspended, statusResult);
        }

        [Fact]
        public void ReportPlayer_SecondDifferentReporterInADay_ReturnsSent()
        {
            AddReporterWithGame(SecondReporterId, SecondReporterName);
            _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));

            ReportStatus statusResult = _service.ReportPlayer(SecondReporterName, CreateDetails(ReportedName));

            Assert.Equal(ReportStatus.Sent, statusResult);
        }

        [Fact]
        public void ReportPlayer_ThreeReportsOfTheSamePlayerOnThreeDays_DoesNotSuspendThePlayer()
        {
            _reports.Add(CreateOldReport(TwoDaysAgo));
            _reports.Add(CreateOldReport(ThreeDaysAgo));
            _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));

            Assert.Empty(_players.FindLocks(ReportedId));
        }

        [Fact]
        public void ReportPlayer_TwoDifferentReporters_DoesNotSuspendThePlayer()
        {
            AddReporterWithGame(SecondReporterId, SecondReporterName);
            _service.ReportPlayer(ReporterName, CreateDetails(ReportedName));

            _service.ReportPlayer(SecondReporterName, CreateDetails(ReportedName));

            Assert.Empty(_players.FindLocks(ReportedId));
        }

        private void AddReporterWithGame(int reporterId, string reporterName)
        {
            _players.Add(new Player { Id = reporterId, Username = reporterName, DisplayName = reporterName });

            var game = new GameHistory { Id = reporterId, EndDate = DateTime.UtcNow };
            game.GameHistoryPlayer.Add(new GameHistoryPlayer { GameId = reporterId, PlayerId = reporterId });
            game.GameHistoryPlayer.Add(new GameHistoryPlayer { GameId = reporterId, PlayerId = ReportedId });
            _reports.AddGame(game);
        }

        private static PlayerReport CreateOldReport(int daysAgo)
        {
            return new PlayerReport
            {
                ReporterId = ReporterId,
                ReportedId = ReportedId,
                Reason = ReportReason.OffensiveLanguage.ToString(),
                ReportDate = DateTime.UtcNow.AddDays(daysAgo)
            };
        }

        private static ReportDetails CreateDetails(string reportedName)
        {
            return new ReportDetails
            {
                ReportedName = reportedName,
                Reason = ReportReason.OffensiveLanguage,
                Comment = Comment
            };
        }

        private static GameHistory CreateGame(DateTime endDate)
        {
            var game = new GameHistory { Id = GameId, EndDate = endDate };
            game.GameHistoryPlayer.Add(new GameHistoryPlayer { GameId = GameId, PlayerId = ReporterId });
            game.GameHistoryPlayer.Add(new GameHistoryPlayer { GameId = GameId, PlayerId = ReportedId });

            return game;
        }
    }
}
