using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Reads the totals of the players from the results of the games already played.
    /// </summary>
    public class RankingRepository : IRankingRepository
    {
        private const int NoExperience = 0;

        private static readonly string _annulledStatus = PlayerResultStatus.Annulled.ToString();

        /// <summary>
        /// Gets the totals of every player who finished at least one game, so each player has a position.
        /// </summary>
        /// <returns>The totals of the players, or an empty list if there are no games played.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public List<PlayerRankingRecord> GetRanking()
        {
            List<PlayerRankingRecord> ranking = DatabaseOperation.Query(
                SelectRanking,
                LogMessages.RankingFailedMessage);

            return ranking;
        }

        private static List<PlayerRankingRecord> SelectRanking(YachtDiceContext context)
        {
            Expression<Func<GameHistoryPlayer, bool>> isCounted =
                historyPlayer => historyPlayer.Status != _annulledStatus;
            List<PlayerRankingRecord> ranking = context.GameHistoryPlayer
                .Where(isCounted)
                .GroupBy(historyPlayer => historyPlayer.PlayerId)
                .Select(group => new
                {
                    PlayerId = group.Key,
                    TotalPoints = group.Sum(historyPlayer => historyPlayer.FinalScore),
                    Wins = group.Count(historyPlayer => historyPlayer.IsWinner == true),
                    GamesPlayed = group.Count()
                })
                .Join(
                    context.Player,
                    playerTotals => playerTotals.PlayerId,
                    player => player.Id,
                    (playerTotals, player) => new PlayerRankingRecord
                    {
                        DisplayName = player.DisplayName,
                        AvatarId = player.AvatarId,
                        TotalPoints = playerTotals.TotalPoints,
                        Wins = playerTotals.Wins,
                        GamesPlayed = playerTotals.GamesPlayed,
                        Experience = player.XP ?? NoExperience
                    })
                .ToList();

            return ranking;
        }
    }
}
