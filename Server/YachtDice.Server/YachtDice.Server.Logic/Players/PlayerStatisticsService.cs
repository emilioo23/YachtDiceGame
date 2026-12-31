using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Game;

namespace YachtDice.Server.Logic.Players
{
    /// <summary>
    /// Calculates the statistics of the players from their game history.
    /// </summary>
    public class PlayerStatisticsService : IPlayerStatisticsService
    {
        private const int EmptyCount = 0;
        private const int NoBonusPoints = 0;
        private const int PercentageFactor = 100;
        private const int MaxHistoryGames = 20;
        private const string OpponentSeparator = ", ";

        private readonly IPlayerLookup _playerLookup;
        private readonly IGameHistoryRepository _gameHistoryRepository;
        private readonly LevelTable _levelTable;

        /// <summary>
        /// Initializes the service with the data access and the table of levels it needs.
        /// </summary>
        /// <param name="playerLookup">Repository used to read players.</param>
        /// <param name="gameHistoryRepository">Repository used to read the game results.</param>
        /// <param name="levelTable">Experience that each level needs, used to calculate the level.</param>
        public PlayerStatisticsService(
            IPlayerLookup playerLookup,
            IGameHistoryRepository gameHistoryRepository,
            LevelTable levelTable)
        {
            _playerLookup = playerLookup
                ?? throw new ArgumentNullException(nameof(playerLookup),
                    LogMessages.PlayerStatisticsNullDependencyMessage);
            _gameHistoryRepository = gameHistoryRepository
                ?? throw new ArgumentNullException(nameof(gameHistoryRepository),
                    LogMessages.PlayerStatisticsNullDependencyMessage);
            _levelTable = levelTable ?? throw new ArgumentNullException(nameof(levelTable),
                LogMessages.PlayerStatisticsNullDependencyMessage);
        }

        /// <summary>
        /// Gets the statistics of the player with the given display name or username.
        /// </summary>
        /// <param name="playerName">Display name or username of the player.</param>
        /// <returns>The statistics; they are empty if the player does not exist.</returns>
        public PlayerStatistics GetStatistics(string playerName)
        {
            List<Player> foundPlayers = _playerLookup.FindByName(playerName);
            Player player = foundPlayers.FirstOrDefault();
            var statistics = new PlayerStatistics();

            if (player != null)
            {
                List<GameHistoryPlayer> countedGames = _gameHistoryRepository.FindByPlayerId(player.Id);
                List<GameHistoryPlayer> computerGames = _gameHistoryRepository.FindComputerGames(player.Id);
                statistics = BuildStatistics(player, countedGames);
                statistics.GamesAgainstComputer = computerGames.Count;
                statistics.WinsAgainstComputer = CountWins(computerGames);
            }

            return statistics;
        }

        /// <summary>
        /// Gets the most recent games of a player, from the newest to the oldest.
        /// </summary>
        /// <param name="playerName">Name of the player.</param>
        /// <returns>The games of the player, or an empty list if the player does not exist or has no games.</returns>
        /// <exception cref="DataAccessException">The history could not be read.</exception>
        public List<PlayedGameSummary> GetRecentGames(string playerName)
        {
            Player player = _playerLookup.FindByName(playerName).FirstOrDefault();
            var games = new List<PlayedGameSummary>();

            if (player != null)
            {
                List<PlayedGameRecord> gameRecords = _gameHistoryRepository.FindRecentGames(player.Id, MaxHistoryGames);
                Func<PlayedGameRecord, int> readGameId = gameRecord => gameRecord.GameId;

                foreach (IGrouping<int, PlayedGameRecord> game in gameRecords.GroupBy(readGameId))
                {
                    games.Add(SummarizeGame(player.Id, game.ToList()));
                }
            }

            Func<PlayedGameSummary, DateTime> readPlayedAt = summary => summary.PlayedAt;

            return games.OrderByDescending(readPlayedAt).ToList();
        }

        /// <summary>
        /// Gets the scorecards of a past game. Only a player who took part in the game can see them.
        /// </summary>
        /// <param name="playerName">Name of the player who asks.</param>
        /// <param name="gameId">Identifier of the game.</param>
        /// <returns>The scorecards of the registered players; an empty list if the player did not take part.</returns>
        /// <exception cref="DataAccessException">The scorecards could not be read.</exception>
        public List<SavedScorecard> GetScorecards(string playerName, int gameId)
        {
            List<ScorecardRecord> scorecardRecords = _gameHistoryRepository.FindScorecards(gameId);
            Func<ScorecardRecord, bool> isOwnScorecard = scorecardRecord =>
                string.Equals(scorecardRecord.PlayerName, playerName, StringComparison.OrdinalIgnoreCase);
            bool hasPlayedTheGame = scorecardRecords.Any(isOwnScorecard);
            var scorecards = new List<SavedScorecard>();

            if (hasPlayedTheGame)
            {
                scorecards = scorecardRecords.Select(ToSavedScorecard).ToList();
            }

            return scorecards;
        }

        private static int CalculateComputerTotal(ScorecardRecord scorecardRecord)
        {
            int upperBonus = scorecardRecord.HasUpperBonus ? ScoreCard.UpperBonusPoints : NoBonusPoints;
            int boxPoints = scorecardRecord.Scores.Sum(score => score.Points);

            return boxPoints + upperBonus + (scorecardRecord.YachtBonusCount * ScoreCard.YachtBonusPoints);
        }

        private static SavedScorecard ToSavedScorecard(ScorecardRecord scorecardRecord)
        {
            Func<ScoreRecord, SavedScore> toSavedScore = score => new SavedScore
            {
                Category = score.CategoryName,
                Points = score.Points,
                IsUsed = score.IsUsed
            };
            int scorecardTotal = scorecardRecord.Total;

            if (scorecardRecord.PlayerName == null)
            {
                scorecardTotal = CalculateComputerTotal(scorecardRecord);
            }

            var savedScorecard = new SavedScorecard
            {
                PlayerName = scorecardRecord.PlayerName ?? string.Empty,
                Total = scorecardTotal,
                HasUpperBonus = scorecardRecord.HasUpperBonus,
                YachtBonusCount = scorecardRecord.YachtBonusCount,
                Scores = scorecardRecord.Scores.Select(toSavedScore).ToList()
            };

            return savedScorecard;
        }

        private static PlayedGameSummary SummarizeGame(int playerId, List<PlayedGameRecord> game)
        {
            Func<PlayedGameRecord, bool> isOwnRecord = gameRecord => gameRecord.PlayerId == playerId;
            Func<PlayedGameRecord, bool> isOpponent = gameRecord => gameRecord.PlayerId != playerId;
            Func<PlayedGameRecord, string> readName = gameRecord => gameRecord.PlayerName;
            Func<PlayedGameRecord, int> readScore = gameRecord => gameRecord.FinalScore;
            PlayedGameRecord ownRecord = game.First(isOwnRecord);
            List<PlayedGameRecord> opponents = game.Where(isOpponent).ToList();

            int bestOpponentScore = EmptyCount;

            if (opponents.Count > EmptyCount)
            {
                bestOpponentScore = opponents.Max(readScore);
            }

            var summary = new PlayedGameSummary
            {
                GameId = ownRecord.GameId,
                PlayedAt = ownRecord.EndDate ?? DateTime.MinValue,
                IsWin = ownRecord.IsWinner,
                IsAnnulled = ownRecord.IsAnnulled,
                OwnScore = ownRecord.FinalScore,
                BestOpponentScore = bestOpponentScore,
                Opponents = string.Join(OpponentSeparator, opponents.Select(readName)),
                IsAgainstComputer = ownRecord.IsAgainstComputer
            };

            return summary;
        }

        private PlayerStatistics BuildStatistics(Player player, List<GameHistoryPlayer> games)
        {
            int gamesPlayed = games.Count;
            int wins = CountWins(games);
            int experience = LevelTable.CorrectExperience(player.XP);

            var statistics = new PlayerStatistics
            {
                GamesPlayed = gamesPlayed,
                Wins = wins,
                BestScore = FindBestScore(games),
                WinRatePercentage = CalculateWinRate(wins, gamesPlayed),
                Level = _levelTable.GetLevel(experience),
                Experience = experience
            };

            return statistics;
        }

        private static int CountWins(List<GameHistoryPlayer> games)
        {
            Func<GameHistoryPlayer, bool> isWinner = historyPlayer => historyPlayer.IsWinner == true;

            return games.Count(isWinner);
        }

        private static int FindBestScore(List<GameHistoryPlayer> games)
        {
            int bestScore = EmptyCount;

            if (games.Count > EmptyCount)
            {
                bestScore = games.Max(historyPlayer => historyPlayer.FinalScore);
            }

            return bestScore;
        }

        private static int CalculateWinRate(int wins, int gamesPlayed)
        {
            int winRate = EmptyCount;

            if (gamesPlayed > EmptyCount)
            {
                winRate = (int)Math.Round((double)wins * PercentageFactor / gamesPlayed);
            }

            return winRate;
        }
    }
}