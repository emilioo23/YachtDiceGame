using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation of the game history data access.
    /// </summary>
    public class GameHistoryRepository : IGameHistoryRepository, IGameResultRepository
    {
        private const string ArchivedRoomName = "Finished game";
        private const string RoomCodeFormat = "N";
        private const int RoomCodeLength = 6;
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
        /// Saves the result of a game that just finished, with the players who took part in it, and updates
        /// the experience of each player in the same transaction. The rooms are not stored while
        /// the game runs, so a row of the room is created only to link the result to it.
        /// </summary>
        /// <param name="gameResult">Result of the game.</param>
        /// <exception cref="ArgumentNullException">The result is null.</exception>
        /// <exception cref="DataAccessException">The database could not be updated.</exception>
        public void Save(GameResultRecord gameResult)
        {
            if (gameResult == null)
            {
                throw new ArgumentNullException(nameof(gameResult), LogMessages.NullResultMessage);
            }

            DatabaseOperation.Save(context => AddResult(context, gameResult), LogMessages.GameHistorySaveFailedMessage);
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
        /// Finds the saved scorecards of a game, one for each registered player.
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
                    HasUpperBonus = scorecard.UpperBonus ?? false,
                    YachtBonusCount = scorecard.YachtBonusCt ?? NoYachtBonus,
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

        private static Scorecard AddScorecard(YachtDiceContext context, GameHistory game, PlayerResultRecord player)
        {
            var scorecard = new Scorecard
            {
                GameHistory = game,
                UpperBonus = player.HasUpperBonus,
                YachtBonusCt = player.YachtBonusCount
            };

            foreach (ScoreRecord score in player.Scores)
            {
                Expression<Func<Category, bool>> isCategory = category => category.Name == score.CategoryName;
                Category savedCategory = context.Category.FirstOrDefault(isCategory);

                if (savedCategory != null)
                {
                    scorecard.ScorecardEntry.Add(new ScorecardEntry
                    {
                        Category = savedCategory,
                        Points = score.Points,
                        IsUsed = score.IsUsed
                    });
                }
            }

            context.Scorecard.Add(scorecard);

            return scorecard;
        }

        private static RoomRecordType ChooseRoomType(GameResultRecord gameResult)
        {
            RoomRecordType roomType = RoomRecordType.Public;

            if (gameResult.HasComputer)
            {
                roomType = RoomRecordType.Computer;
            }
            else if (gameResult.IsPrivate)
            {
                roomType = RoomRecordType.Private;
            }

            return roomType;
        }

        private static void AddResult(YachtDiceContext context, GameResultRecord gameResult)
        {
            DateTime now = DateTime.UtcNow;
            RoomRecordType roomType = ChooseRoomType(gameResult);
            var room = new Room
            {
                HostPlayerId = gameResult.HostPlayerId,
                Code = CreateUnusedRoomCode(context),
                RoomName = ArchivedRoomName,
                MaxPlayers = gameResult.MaxPlayers,
                RoomType = roomType.ToString(),
                Status = RoomRecordStatus.Finished.ToString(),
                CreateDate = now
            };
            var game = new GameHistory { Room = room, EndDate = now };

            foreach (PlayerResultRecord player in gameResult.Players)
            {
                game.GameHistoryPlayer.Add(new GameHistoryPlayer
                {
                    PlayerId = player.PlayerId,
                    FinalScore = player.FinalScore,
                    IsWinner = player.IsWinner,
                    Status = player.Status.ToString()
                });
                UpdateProgress(context, player);
                Scorecard scorecard = AddScorecard(context, game, player);
                scorecard.PlayerId = player.PlayerId;
            }

            foreach (PlayerResultRecord computer in gameResult.ComputerPlayers)
            {
                AddScorecard(context, game, computer);
            }

            context.GameHistory.Add(game);
        }

        private static void UpdateProgress(YachtDiceContext context, PlayerResultRecord player)
        {
            Player account = context.Player.Find(player.PlayerId);

            if (account != null)
            {
                account.XP = player.Experience;
            }
        }

        private static string CreateUnusedRoomCode(YachtDiceContext context)
        {
            string roomCode;
            bool isUsed;

            do
            {
                string uniqueText = Guid.NewGuid().ToString(RoomCodeFormat, CultureInfo.InvariantCulture);

                roomCode = string.Concat(uniqueText.Take(RoomCodeLength)).ToUpperInvariant();

                Expression<Func<Room, bool>> hasCode = candidate => candidate.Code == roomCode;
                isUsed = context.Room.Any(hasCode);
            }
            while (isUsed);

            return roomCode;
        }
    }
}