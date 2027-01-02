using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the game history data access.
    /// </summary>
    public class GameHistoryRepository : IGameHistoryRepository
    {
        private const int NoYachtBonus = 0;

        private static readonly string _annulledStatus = PlayerResultStatus.Annulled.ToString();
        private static readonly string _computerType = RoomRecordType.Computer.ToString();

        /// <summary>
        /// Gets the result of every game that a player played, without the annulled ones.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The results of the player, or an empty list if there are none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<GameHistoryPlayer> FindByPlayerId(int playerId)
        {
            List<GameHistoryPlayer> countedGames = DatabaseOperation.Query(
                context => SelectByPlayerId(context, playerId),
                LogMessages.FindByPlayerFailedMessage);

            return countedGames;
        }

        /// <summary>
        /// Gets the result of every game that a player played against at least one computer player, without the
        /// annulled ones.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The results of the player, or an empty list if there are none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<GameHistoryPlayer> FindComputerGames(int playerId)
        {
            List<GameHistoryPlayer> computerGames = DatabaseOperation.Query(
                context => SelectComputerGames(context, playerId),
                LogMessages.ComputerGamesFailedMessage);

            return computerGames;
        }

        /// <summary>
        /// Gets the most recent games of a player, with the score of every player who took part in them.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="maxGames">Maximum number of games to return.</param>
        /// <returns>One record for each player of each game, or an empty list if the player has no games.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<PlayedGameRecord> FindRecentGames(int playerId, int maxGames)
        {
            List<PlayedGameRecord> games = DatabaseOperation.Query(
                context => SelectRecentGames(context, playerId, maxGames),
                LogMessages.RecentGamesFailedMessage);

            return games;
        }

        /// <summary>
        /// Finds the saved scorecards of a game, one for each player. The name is null in the ones of the computer.
        /// </summary>
        /// <param name="gameId">Identifier of the game.</param>
        /// <returns>The scorecards, or an empty list if the game has none.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<ScorecardRecord> FindScorecards(int gameId)
        {
            List<ScorecardRecord> scorecards = DatabaseOperation.Query(
                context => SelectScorecards(context, gameId),
                LogMessages.ScorecardsFailedMessage);

            return scorecards;
        }

        private static List<PlayedGameRecord> SelectRecentGames(YachtDiceContext context, int playerId, int maxGames)
        {
            Expression<Func<GameHistoryPlayer, bool>> isSamePlayer =
                historyPlayer => historyPlayer.PlayerId == playerId;
            Expression<Func<GameHistoryPlayer, DateTime?>> readEndDate =
                historyPlayer => historyPlayer.GameHistory.EndDate;
            Expression<Func<GameHistoryPlayer, int>> readGameId = historyPlayer => historyPlayer.GameId;
            List<int> gameIds = context.GameHistoryPlayer
                .Where(isSamePlayer)
                .OrderByDescending(readEndDate)
                .Select(readGameId)
                .Take(maxGames)
                .ToList();
            Expression<Func<GameHistoryPlayer, bool>> isInRecentGames =
                historyPlayer => gameIds.Contains(historyPlayer.GameId);
            Expression<Func<GameHistoryPlayer, PlayedGameRecord>> createRecord = historyPlayer => new PlayedGameRecord
            {
                GameId = historyPlayer.GameId,
                EndDate = historyPlayer.GameHistory.EndDate,
                PlayerId = historyPlayer.PlayerId,
                PlayerName = historyPlayer.Player.DisplayName,
                FinalScore = historyPlayer.FinalScore,
                IsWinner = historyPlayer.IsWinner == true,
                IsAnnulled = historyPlayer.Status == _annulledStatus,
                IsAgainstComputer = historyPlayer.GameHistory.Room.RoomType == _computerType
            };

            return context.GameHistoryPlayer.Where(isInRecentGames).Select(createRecord).ToList();
        }

        private static IQueryable<GameHistoryPlayer> QueryCountedGames(YachtDiceContext context, int playerId)
        {
            Expression<Func<GameHistoryPlayer, bool>> isCountedGameOfPlayer =
                historyPlayer => historyPlayer.PlayerId == playerId && historyPlayer.Status != _annulledStatus;

            return context.GameHistoryPlayer.Where(isCountedGameOfPlayer);
        }

        private static List<GameHistoryPlayer> SelectByPlayerId(YachtDiceContext context, int playerId)
        {
            return QueryCountedGames(context, playerId).ToList();
        }

        private static List<GameHistoryPlayer> SelectComputerGames(YachtDiceContext context, int playerId)
        {
            Expression<Func<GameHistoryPlayer, bool>> isAgainstComputer =
                historyPlayer => historyPlayer.GameHistory.Room.RoomType == _computerType;

            return QueryCountedGames(context, playerId).Where(isAgainstComputer).ToList();
        }

        private static List<ScorecardRecord> SelectScorecards(YachtDiceContext context, int gameId)
        {
            Expression<Func<Scorecard, bool>> isOfGame = scorecard => scorecard.GameId == gameId;
            List<ScorecardRecord> scorecards = context.Scorecard
                .Where(isOfGame)
                .Select(scorecard => new ScorecardRecord
                {
                    PlayerName = scorecard.Player.DisplayName,
                    Total = scorecard.GameHistory.GameHistoryPlayer
                        .Where(historyPlayer => historyPlayer.PlayerId == scorecard.PlayerId)
                        .Select(historyPlayer => historyPlayer.FinalScore)
                        .FirstOrDefault(),
                    HasUpperBonus = scorecard.HasUpperBonus ?? false,
                    YachtBonusCount = scorecard.YachtBonusCount ?? NoYachtBonus,
                    Scores = scorecard.ScorecardEntry
                        .OrderBy(scorecardEntry => scorecardEntry.CategoryId)
                        .Select(scorecardEntry => new ScoreRecord
                        {
                            CategoryName = scorecardEntry.Category.Name,
                            Points = scorecardEntry.Points,
                            IsUsed = scorecardEntry.IsUsed ?? false
                        })
                        .ToList()
                })
                .ToList();

            return scorecards;
        }
    }
}