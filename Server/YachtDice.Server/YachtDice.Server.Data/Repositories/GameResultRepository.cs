using System;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Entity Framework implementation that saves the results of the games that finish.
    /// </summary>
    public class GameResultRepository : IGameResultRepository
    {
        private const string ArchivedRoomName = "Finished game";
        private const string RoomCodeFormat = "N";
        private const int RoomCodeLength = 6;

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
                Func<Category, bool> hasName = category => category.Name == score.CategoryName;
                Category savedCategory = context.Category.Local.FirstOrDefault(hasName);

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
            context.Category.Load();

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
