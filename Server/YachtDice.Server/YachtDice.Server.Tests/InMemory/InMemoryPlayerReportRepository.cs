using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Keeps the reports between players and the games they played together in memory, so the tests do not need
    /// the database.
    /// </summary>
    internal sealed class InMemoryPlayerReportRepository : IPlayerReportRepository
    {
        private const int NoGameId = 0;

        private readonly List<PlayerReport> _reports = new List<PlayerReport>();
        private readonly List<GameHistory> _games = new List<GameHistory>();

        /// <summary>
        /// Gets the reports saved so far.
        /// </summary>
        public IReadOnlyList<PlayerReport> Reports => _reports;

        /// <summary>
        /// Registers a finished game with the players who took part, so they can report each other.
        /// </summary>
        /// <param name="game">Game with its identifier, its end date and its players.</param>
        public void AddGame(GameHistory game)
        {
            _games.Add(game);
        }

        /// <summary>
        /// Saves a new report.
        /// </summary>
        /// <param name="report">Report with the two players, the reason and the game where it happened.</param>
        public void Add(PlayerReport report)
        {
            _reports.Add(report);
        }

        /// <summary>
        /// Indicates whether a player already reported another player after a moment.
        /// </summary>
        /// <param name="reporterId">Identifier of the player who reports.</param>
        /// <param name="reportedId">Identifier of the player who is reported.</param>
        /// <param name="since">Only the reports made after this moment count.</param>
        /// <returns>True if there is already a report between them in that time.</returns>
        public bool HasReportSince(int reporterId, int reportedId, DateTime since)
        {
            Func<PlayerReport, bool> isRecentFromPair = report =>
                report.ReporterId == reporterId && report.ReportedId == reportedId && report.ReportDate >= since;

            return _reports.Any(isRecentFromPair);
        }

        /// <summary>
        /// Counts how many different players reported a player after a moment.
        /// </summary>
        /// <param name="reportedId">Identifier of the player who is reported.</param>
        /// <param name="since">Only the reports made after this moment count.</param>
        /// <returns>The number of different players who reported the player in that time.</returns>
        public int CountReportersSince(int reportedId, DateTime since)
        {
            Func<PlayerReport, bool> isRecentAgainstPlayer = report =>
                report.ReportedId == reportedId && report.ReportDate >= since;

            return _reports.Where(isRecentAgainstPlayer).Select(report => report.ReporterId).Distinct().Count();
        }

        /// <summary>
        /// Finds the last saved game where both players took part, finished after a moment.
        /// </summary>
        /// <param name="firstPlayerId">Identifier of one of the players.</param>
        /// <param name="secondPlayerId">Identifier of the other player.</param>
        /// <param name="since">Only the games finished after this moment count.</param>
        /// <returns>The identifier of the game, or zero if they did not play together in that time.</returns>
        public int FindLastSharedGameId(int firstPlayerId, int secondPlayerId, DateTime since)
        {
            Func<GameHistory, bool> isRecentWithBoth = game =>
                game.EndDate >= since && HasPlayer(game, firstPlayerId) && HasPlayer(game, secondPlayerId);
            GameHistory lastGame = _games
                .Where(isRecentWithBoth)
                .OrderByDescending(game => game.EndDate)
                .FirstOrDefault();
            int gameId = NoGameId;

            if (lastGame != null)
            {
                gameId = lastGame.Id;
            }

            return gameId;
        }

        private static bool HasPlayer(GameHistory game, int playerId)
        {
            Func<GameHistoryPlayer, bool> isPlayer = historyPlayer => historyPlayer.PlayerId == playerId;

            return game.GameHistoryPlayer.Any(isPlayer);
        }
    }
}
