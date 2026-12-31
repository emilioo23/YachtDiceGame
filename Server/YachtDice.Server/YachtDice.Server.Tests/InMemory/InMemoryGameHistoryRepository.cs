using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Keeps the saved results of the games in memory so the tests do not need the database.
    /// </summary>
    internal sealed class InMemoryGameHistoryRepository : IGameHistoryRepository, IGameResultRepository
    {
        private readonly List<GameResultRecord> _savedResults = new List<GameResultRecord>();
        private readonly List<GameHistoryPlayer> _entries = new List<GameHistoryPlayer>();
        private readonly List<GameHistoryPlayer> _computerGames = new List<GameHistoryPlayer>();
        private readonly List<PlayedGameRecord> _playedGames = new List<PlayedGameRecord>();

        private readonly Dictionary<int, List<ScorecardRecord>> _scorecardsByGame =
            new Dictionary<int, List<ScorecardRecord>>();

        /// <summary>
        /// Gets the results saved so far, in the order in which they were saved.
        /// </summary>
        public IReadOnlyList<GameResultRecord> SavedResults => _savedResults;

        /// <summary>
        /// Gets the results of the games that were added for a player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The results of the player, or an empty list if there are none.</returns>
        public List<GameHistoryPlayer> FindByPlayerId(int playerId)
        {
            Func<GameHistoryPlayer, bool> belongsToPlayer = historyPlayer => historyPlayer.PlayerId == playerId;

            return _entries.Where(belongsToPlayer).ToList();
        }

        /// <summary>
        /// Adds a game that a player already played, so it counts in the statistics of the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="finalScore">Score of the player in the game.</param>
        /// <param name="isWinner">True if the player won the game.</param>
        public void AddPlayedGame(int playerId, int finalScore, bool isWinner)
        {
            _entries.Add(new GameHistoryPlayer { PlayerId = playerId, FinalScore = finalScore, IsWinner = isWinner });
        }

        /// <summary>
        /// Gets the results of the games against the computer that were added for a player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The results of the player, or an empty list if there are none.</returns>
        public List<GameHistoryPlayer> FindComputerGames(int playerId)
        {
            Func<GameHistoryPlayer, bool> belongsToPlayer = historyPlayer => historyPlayer.PlayerId == playerId;

            return _computerGames.Where(belongsToPlayer).ToList();
        }

        /// <summary>
        /// Adds a game against the computer that a player already played, so it counts in the statistics of the
        /// player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="finalScore">Score of the player in the game.</param>
        /// <param name="isWinner">True if the player won the game.</param>
        public void AddComputerGame(int playerId, int finalScore, bool isWinner)
        {
            var historyPlayer = new GameHistoryPlayer
            {
                PlayerId = playerId,
                FinalScore = finalScore,
                IsWinner = isWinner
            };

            _entries.Add(historyPlayer);
            _computerGames.Add(historyPlayer);
        }

        /// <summary>
        /// Gets the most recent games of a player, with the score of every player who took part in them.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <param name="maxGames">Maximum number of games to return.</param>
        /// <returns>One record for each player of each game, or an empty list if the player has no games.</returns>
        public List<PlayedGameRecord> FindRecentGames(int playerId, int maxGames)
        {
            Func<PlayedGameRecord, bool> belongsToPlayer = record => record.PlayerId == playerId;
            Func<PlayedGameRecord, DateTime?> readEndDate = record => record.EndDate;
            Func<PlayedGameRecord, int> readGameId = record => record.GameId;
            List<int> recentIds = _playedGames
                .Where(belongsToPlayer)
                .OrderByDescending(readEndDate)
                .Select(readGameId)
                .Take(maxGames)
                .ToList();
            Func<PlayedGameRecord, bool> isInRecentGames = record => recentIds.Contains(record.GameId);

            return _playedGames.Where(isInRecentGames).ToList();
        }

        /// <summary>
        /// Adds one player of a game that already finished, so the game appears in the recent games.
        /// </summary>
        /// <param name="record">What the player scored in the game.</param>
        public void AddPlayedGameRecord(PlayedGameRecord record)
        {
            _playedGames.Add(record);
        }

        /// <summary>
        /// Finds the scorecards that were added for a game.
        /// </summary>
        /// <param name="gameId">Identifier of the game.</param>
        /// <returns>The scorecards, or an empty list if the game has none.</returns>
        public List<ScorecardRecord> FindScorecards(int gameId)
        {
            var scorecards = new List<ScorecardRecord>();

            if (_scorecardsByGame.TryGetValue(gameId, out List<ScorecardRecord> savedScorecards))
            {
                scorecards.AddRange(savedScorecards);
            }

            return scorecards;
        }

        /// <summary>
        /// Saves the scorecards of a game that already finished.
        /// </summary>
        /// <param name="gameId">Identifier of the game.</param>
        /// <param name="scorecards">Scorecard of each player of the game.</param>
        public void AddScorecards(int gameId, params ScorecardRecord[] scorecards)
        {
            _scorecardsByGame[gameId] = scorecards.ToList();
        }

        /// <summary>
        /// Remembers the result of a game that just finished.
        /// </summary>
        /// <param name="gameResult">Result of the game.</param>
        public void Save(GameResultRecord gameResult)
        {
            _savedResults.Add(gameResult);
        }
    }
}
