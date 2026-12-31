using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Saves the result of a finished game in the history. Only the registered players are saved: the server
    /// looks for each name of the game among the accounts, and the names that do not belong to any account,
    /// like the guests, are left out. A player who was not in the game when it finished is saved as
    /// abandoned and cannot be the winner. If the game was annulled, every saved player gets that status and
    /// nobody is the winner. Each saved player also gets the experience earned in the game;
    /// the level is not saved because it is calculated from the experience.
    /// </summary>
    public sealed class GameResultRecorder : IGameResultRecorder
    {
        private const int NoBonusPoints = 0;

        private readonly IPlayerLookup _playerLookup;
        private readonly IGameResultRepository _resultRepository;

        /// <summary>
        /// Initializes the recorder with the data access it needs.
        /// </summary>
        /// <param name="playerLookup">Data access used to find the accounts by their name.</param>
        /// <param name="resultRepository">Data access where the results are saved.</param>
        public GameResultRecorder(IPlayerLookup playerLookup, IGameResultRepository resultRepository)
        {
            _playerLookup = playerLookup
                ?? throw new ArgumentNullException(nameof(playerLookup), LogMessages.NullPlayerRepositoryMessage);
            _resultRepository = resultRepository
                ?? throw new ArgumentNullException(nameof(resultRepository),
                    LogMessages.NullGameHistoryRepositoryMessage);
        }

        /// <summary>
        /// Saves the result of a finished game for the registered players who took part in it.
        /// </summary>
        /// <param name="settings">Settings of the room where the game was played.</param>
        /// <param name="snapshot">Final state of the game.</param>
        /// <exception cref="ArgumentNullException">The settings or the snapshot are null.</exception>
        /// <exception cref="Data.Exceptions.DataAccessException">The result could not be saved.</exception>
        public void Record(RoomSettings settings, GameSnapshot snapshot)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings), LogMessages.NullSettingsMessage);
            }

            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot), LogMessages.NullSnapshotMessage);
            }

            var gameResult = new GameResultRecord
            {
                MaxPlayers = settings.MaxPlayers,
                IsPrivate = settings.IsPrivate,
                HasComputer = snapshot.Players.Any(player => player.IsComputer),
                IsAnnulled = snapshot.IsAnnulled
            };
            var savedPlayerIds = new HashSet<int>();

            Func<PlayerSnapshot, bool> isPerson = candidate => !candidate.IsComputer;

            foreach (PlayerSnapshot player in snapshot.Players.Where(isPerson))
            {
                AddIfRegistered(gameResult, savedPlayerIds, player);
            }

            Func<PlayerSnapshot, bool> isComputer = candidate => candidate.IsComputer;

            foreach (PlayerSnapshot computer in snapshot.Players.Where(isComputer))
            {
                gameResult.ComputerPlayers.Add(CreateComputerResult(computer));
            }

            if (gameResult.Players.Count > 0)
            {
                gameResult.HostPlayerId = gameResult.Players.First().PlayerId;
                _resultRepository.Save(gameResult);
            }
        }

        private void AddIfRegistered(GameResultRecord gameResult, ISet<int> savedPlayerIds, PlayerSnapshot player)
        {
            Player account = _playerLookup.FindByName(player.Name).FirstOrDefault();

            if (account != null && savedPlayerIds.Add(account.Id))
            {
                gameResult.Players.Add(CreatePlayerResult(account, player, gameResult.IsAnnulled));
            }
        }

        private static PlayerResultRecord CreateComputerResult(PlayerSnapshot computer)
        {
            var computerResult = new PlayerResultRecord
            {
                FinalScore = computer.Total,
                IsWinner = computer.IsWinner,
                Status = PlayerResultStatus.Completed,
                HasUpperBonus = computer.UpperBonus > NoBonusPoints,
                YachtBonusCount = computer.YachtBonus / ScoreCard.YachtBonusPoints,
                Scores = computer.Scores.Select(ToScoreRecord).ToList()
            };

            return computerResult;
        }

        private static ScoreRecord ToScoreRecord(ScoreEntry scoreEntry)
        {
            var scoreRecord = new ScoreRecord
            {
                CategoryName = scoreEntry.Category.ToString(),
                Points = scoreEntry.Points,
                IsUsed = scoreEntry.IsFilled
            };

            return scoreRecord;
        }

        private static PlayerResultStatus ChooseStatus(PlayerSnapshot player, bool isAnnulled)
        {
            PlayerResultStatus status = player.IsPresent ? PlayerResultStatus.Completed : PlayerResultStatus.Abandoned;

            if (isAnnulled)
            {
                status = PlayerResultStatus.Annulled;
            }

            return status;
        }

        private PlayerResultRecord CreatePlayerResult(Player account, PlayerSnapshot player, bool isAnnulled)
        {
            PlayerResultStatus status = ChooseStatus(player, isAnnulled);
            int previousExperience = LevelTable.CorrectExperience(account.XP);
            int experience = LevelTable.AddGain(previousExperience, player.ExperienceGained);

            var playerResult = new PlayerResultRecord
            {
                PlayerId = account.Id,
                FinalScore = player.Total,
                IsWinner = player.IsWinner && player.IsPresent,
                Status = status,
                Experience = experience,
                HasUpperBonus = player.UpperBonus > NoBonusPoints,
                YachtBonusCount = player.YachtBonus / ScoreCard.YachtBonusPoints,
                Scores = player.Scores.Select(ToScoreRecord).ToList()
            };

            return playerResult;
        }
    }
}
