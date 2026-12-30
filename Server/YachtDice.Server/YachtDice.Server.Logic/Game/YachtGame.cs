using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Logic.Players;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// The rules of one game: whose turn it is, the dice, the rolls left and the scorecards. It never
    /// trusts the caller: every action says who does it, and the game rejects the action when it is not
    /// allowed. It is not thread-safe: <see cref="GameManager"/> only uses it while it holds its lock.
    /// </summary>
    internal sealed class YachtGame
    {
        private const int NoPlayerIndex = -1;

        /// <summary>
        /// Most times that a player can roll the dice in a turn.
        /// </summary>
        public const int RollsPerTurn = 3;

        private const int NoRolls = 0;
        private const int FirstDieIndex = 0;
        private const int FirstTurnNumber = 1;
        private const int FirstRound = 1;
        private const int LastPlayerCount = 1;
        private const int NoContenders = 0;

        private readonly List<GamePlayer> _players;
        private readonly IDieRoller _dieRoller;
        private readonly ScoreCalculator _calculator = new ScoreCalculator();
        private readonly int[] _dice = new int[DiceHand.DiceCount];
        private readonly bool[] _heldDice = new bool[DiceHand.DiceCount];
        private int _turnIndex;
        private int _rollsMade;
        private int _round;
        private int _version;

        /// <summary>
        /// Initializes a game where the first participant plays the first turn.
        /// </summary>
        /// <param name="participants">Players of the game, in the order of the turns.</param>
        /// <param name="dieRoller">Rolls the dice of the game.</param>
        /// <param name="turnSeconds">Seconds that a player has to play a turn.</param>
        /// <exception cref="ArgumentNullException">The participants or the roller are null.</exception>
        public YachtGame(IEnumerable<GameParticipant> participants, IDieRoller dieRoller, int turnSeconds)
        {
            _players = (participants ?? throw new ArgumentNullException(nameof(participants),
                LogMessages.NullParticipantsMessage))
                .Select(participant => new GamePlayer(participant, new ScoreCard(_calculator)))
                .ToList();
            _dieRoller = dieRoller ?? throw new ArgumentNullException(nameof(dieRoller),
                LogMessages.NullDieRollerMessage);
            TurnSeconds = turnSeconds;
            TurnNumber = FirstTurnNumber;
            _round = FirstRound;
            _turnIndex = NoPlayerIndex;
            _turnIndex = FindNextPlayerIndex();
        }

        /// <summary>
        /// Gets the seconds that a player has to play a turn.
        /// </summary>
        public int TurnSeconds { get; }

        /// <summary>
        /// Gets the number of the turn. It grows each time the turn passes to another player.
        /// </summary>
        public int TurnNumber { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the game already ended.
        /// </summary>
        public bool IsFinished { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the game was cancelled, so it ended without a winner.
        /// </summary>
        public bool IsAnnulled { get; private set; }

        /// <summary>
        /// Tells whether a player takes part in the game. A player who forfeited is out of the game.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>True if the player is in the game.</returns>
        public bool HasPlayer(string playerId)
        {
            Func<GamePlayer, bool> isSamePlayerId = player => player.PlayerId == playerId && !player.HasForfeited;

            return _players.Any(isSamePlayerId);
        }

        /// <summary>
        /// Creates a game from one that was saved before the server stopped. Every player starts absent, so the
        /// game waits until someone comes back. The player who had the turn keeps the dice and the rolls made if
        /// that player is the first to come back.
        /// </summary>
        /// <param name="savedGame">Saved game, with the identifiers that the room gave to the players.</param>
        /// <param name="dieRoller">Rolls the dice of the game.</param>
        /// <param name="turnSeconds">Seconds that a player has to play a turn.</param>
        /// <returns>The restored game.</returns>
        public static YachtGame Restore(GameSnapshot savedGame, IDieRoller dieRoller, int turnSeconds)
        {
            IEnumerable<GameParticipant> participants =
                savedGame.Players.Select(player => new GameParticipant(player.PlayerId, player.Name));
            var game = new YachtGame(participants, dieRoller, turnSeconds);

            game.LoadPlayers(savedGame.Players);
            game.LoadTurn(savedGame);

            return game;
        }

        /// <summary>
        /// Rolls the dice for the player whose turn it is. The first roll of a turn rolls the five dice and
        /// the next rolls only roll the dice that are not held.
        /// </summary>
        /// <param name="playerId">Player who rolls.</param>
        /// <param name="heldDice">One value for each die: true if the die keeps its value.</param>
        /// <returns>The outcome of the action.</returns>
        public GameActionStatus Roll(string playerId, IReadOnlyList<bool> heldDice)
        {
            GameActionStatus status = CheckTurn(playerId);

            if (status == GameActionStatus.Success)
            {
                status = RollIfAllowed(heldDice);
            }

            return status;
        }

        /// <summary>
        /// Writes the points of the current dice in a box and passes the turn to the next player.
        /// </summary>
        /// <param name="playerId">Player who chooses the box.</param>
        /// <param name="category">Box to use.</param>
        /// <returns>The outcome of the action.</returns>
        public GameActionStatus Score(string playerId, ScoreCategory category)
        {
            GameActionStatus status = CheckTurn(playerId);

            if (status == GameActionStatus.Success)
            {
                status = ScoreIfAllowed(category);
            }

            return status;
        }

        /// <summary>
        /// Plays the turn of the current player when the time is over: rolls if the player did not roll yet
        /// and writes the points in the box that gives more points (see <see cref="ComputerSkill"/>).
        /// </summary>
        /// <returns>The outcome of the action.</returns>
        public GameActionStatus AutoPlay()
        {
            var status = GameActionStatus.GameFinished;

            if (!IsFinished && _turnIndex != NoPlayerIndex)
            {
                if (_rollsMade == NoRolls)
                {
                    RollAll();
                }

                status = ScoreIfAllowed(ChooseBestCategory());
            }

            return status;
        }

        /// <summary>
        /// Plays one move of a computer player: the first roll, another roll keeping the dice that its
        /// difficulty chooses, or the points in the best box when no rolls are left or the dice are worth
        /// keeping (see <see cref="ComputerSkill"/> and <see cref="ComputerSkill"/>).
        /// </summary>
        /// <returns>The outcome of the action.</returns>
        public GameActionStatus PlayComputerMove()
        {
            GameActionStatus status;

            if (IsFinished)
            {
                status = GameActionStatus.GameFinished;
            }
            else if (!IsComputerTurn())
            {
                status = GameActionStatus.NotYourTurn;
            }
            else if (ShouldComputerRoll())
            {
                status = RollIfAllowed(_players[_turnIndex].Skill.ChooseHeldDice(_dice));
            }
            else
            {
                status = ApplyScore(ChooseBestCategory());
            }

            return status;
        }

        /// <summary>
        /// Marks that a player is not connected. If it was the turn of that player, the turn passes on. When
        /// that player already rolled, the dice are written in the best box, like when the time is over, so
        /// leaving and coming back does not give new rolls.
        /// </summary>
        /// <param name="playerId">Player who left.</param>
        public void MarkAbsent(string playerId)
        {
            bool hasRolledInTurn = CheckTurn(playerId) == GameActionStatus.Success && _rollsMade > NoRolls;

            if (hasRolledInTurn)
            {
                AutoPlay();
            }

            SetPresence(playerId, false);
        }

        /// <summary>
        /// Marks that a player came back. If nobody could play, the player gets the turn.
        /// </summary>
        /// <param name="playerId">Player who returned.</param>
        public void MarkPresent(string playerId)
        {
            SetPresence(playerId, true);
        }

        /// <summary>
        /// Takes an absent player out of the game for good because the time to come back ran out. The player
        /// loses and cannot return. If only one player is left, the game finishes and that player wins.
        /// </summary>
        /// <param name="playerId">Absent player who did not come back.</param>
        public void Forfeit(string playerId)
        {
            Func<GamePlayer, bool> isSamePlayerId = candidate => candidate.PlayerId == playerId;
            GamePlayer player = _players.FirstOrDefault(isSamePlayerId);

            if (player != null && !IsFinished && !player.IsPresent)
            {
                player.HasForfeited = true;
                FinishIfOnePlayerIsLeft();
            }
        }

        /// <summary>
        /// Cancels the game because a player lost the connection and did not come back in time, and nobody else
        /// is connected to finish it. Nobody wins and nobody earns experience. It does nothing if the game
        /// already ended.
        /// </summary>
        public void Annul()
        {
            if (!IsFinished)
            {
                FinishGame();
                IsAnnulled = true;
            }
        }

        /// <summary>
        /// Removes a player for good, for example because the host kicked the player. If only one player is
        /// left, the game finishes and that player wins, because nobody plays alone.
        /// </summary>
        /// <param name="playerId">Player to remove.</param>
        public void Remove(string playerId)
        {
            Predicate<GamePlayer> isSamePlayerId = player => player.PlayerId == playerId;
            int playerIndex = _players.FindIndex(isSamePlayerId);

            if (playerIndex != NoPlayerIndex)
            {
                bool isCurrentPlayer = playerIndex == _turnIndex;

                RemoveAt(playerIndex);
                FinishIfOnePlayerIsLeft();

                if (isCurrentPlayer && !IsFinished)
                {
                    AdvanceTurn();
                }
            }
        }

        /// <summary>
        /// Creates a copy of the current state of the game.
        /// </summary>
        /// <returns>The snapshot.</returns>
        public GameSnapshot CreateSnapshot()
        {
            _version++;

            var snapshot = new GameSnapshot
            {
                Version = _version,
                IsFinished = IsFinished,
                IsAnnulled = IsAnnulled,
                CurrentPlayerId = GetCurrentPlayerId(),
                IsComputerTurn = IsComputerTurn(),
                TurnNumber = TurnNumber,
                Round = _round,
                RollsLeft = RollsPerTurn - _rollsMade,
                TurnSeconds = TurnSeconds
            };

            FillDice(snapshot);
            FillPlayers(snapshot);

            return snapshot;
        }

        private static PlayerSnapshot CreatePlayerSnapshot(GamePlayer player)
        {
            var snapshot = new PlayerSnapshot(player.PlayerId, player.Name, player.IsPresent)
            {
                IsComputer = player.IsComputer,
                HasForfeited = player.HasForfeited,
                UpperSubtotal = player.Card.UpperSubtotal,
                UpperBonus = player.Card.UpperBonus,
                YachtBonus = player.Card.YachtBonus,
                Total = player.Card.Total
            };

            foreach (ScoreCategory category in ScoreCalculator.All)
            {
                snapshot.Scores.Add(
                    new ScoreEntry(category, player.Card.IsFilled(category), player.Card.GetScore(category)));
            }

            return snapshot;
        }

        private static void MarkWinners(GameSnapshot snapshot)
        {
            List<PlayerSnapshot> contenders = snapshot.Players.Where(player => player.IsPresent).ToList();

            if (contenders.Count > NoContenders)
            {
                int bestTotal = contenders.Max(player => player.Total);

                foreach (PlayerSnapshot player in contenders)
                {
                    player.IsWinner = player.Total == bestTotal;
                }
            }
        }

        private static void AwardExperience(GameSnapshot snapshot)
        {
            foreach (PlayerSnapshot player in snapshot.Players)
            {
                if (player.IsPresent)
                {
                    player.ExperienceGained = LevelTable.CalculateGain(player.Total, player.IsWinner);
                }
            }
        }

        private void LoadPlayers(IList<PlayerSnapshot> savedPlayers)
        {
            for (var playerIndex = 0; playerIndex < _players.Count; playerIndex++)
            {
                PlayerSnapshot savedPlayer = savedPlayers[playerIndex];

                _players[playerIndex].Card.Restore(
                    savedPlayer.Scores,
                    savedPlayer.YachtBonus / ScoreCard.YachtBonusPoints);
                _players[playerIndex].HasForfeited = savedPlayer.HasForfeited;
                _players[playerIndex].IsPresent = false;
                TurnNumber += savedPlayer.Scores.Count;
            }
        }

        private void LoadTurn(GameSnapshot savedGame)
        {
            int rollsMade = RollsPerTurn - savedGame.RollsLeft;
            Predicate<GamePlayer> isCurrentPlayer = player => player.PlayerId == savedGame.CurrentPlayerId;
            _turnIndex = _players.FindIndex(isCurrentPlayer);
            UpdateRound();
            bool hasDice = _turnIndex != NoPlayerIndex
                && rollsMade > NoRolls
                && savedGame.Dice.Count == DiceHand.DiceCount;

            if (hasDice)
            {
                _rollsMade = Math.Min(rollsMade, RollsPerTurn);
                savedGame.Dice.CopyTo(_dice, FirstDieIndex);
                savedGame.HeldDice.CopyTo(_heldDice, FirstDieIndex);
            }
        }

        private GameActionStatus CheckTurn(string playerId)
        {
            GameActionStatus status;

            if (IsFinished)
            {
                status = GameActionStatus.GameFinished;
            }
            else if (!HasPlayer(playerId))
            {
                status = GameActionStatus.PlayerNotInGame;
            }
            else if (_turnIndex == NoPlayerIndex || _players[_turnIndex].PlayerId != playerId)
            {
                status = GameActionStatus.NotYourTurn;
            }
            else
            {
                status = GameActionStatus.Success;
            }

            return status;
        }

        private GameActionStatus RollIfAllowed(IReadOnlyList<bool> heldDice)
        {
            GameActionStatus status;

            if (_rollsMade >= RollsPerTurn)
            {
                status = GameActionStatus.NoRollsLeft;
            }
            else if (_rollsMade == NoRolls)
            {
                RollAll();
                status = GameActionStatus.Success;
            }
            else if (heldDice.Count != DiceHand.DiceCount)
            {
                status = GameActionStatus.InvalidHeldDice;
            }
            else
            {
                RollFree(heldDice);
                status = GameActionStatus.Success;
            }

            return status;
        }

        private GameActionStatus ScoreIfAllowed(ScoreCategory category)
        {
            GameActionStatus status;

            if (_rollsMade == NoRolls)
            {
                status = GameActionStatus.MustRollFirst;
            }
            else
            {
                status = ApplyScore(category);
            }

            return status;
        }

        private GameActionStatus ApplyScore(ScoreCategory category)
        {
            GameActionStatus status = _players[_turnIndex].Card.Score(category, _dice);

            if (status == GameActionStatus.Success)
            {
                AdvanceTurn();
            }

            return status;
        }

        private ScoreCategory ChooseBestCategory()
        {
            return ComputerSkill.Choose(_players[_turnIndex].Card.GetOptions(_dice));
        }

        private void RollAll()
        {
            RollFree(new bool[DiceHand.DiceCount]);
        }

        private void RollFree(IReadOnlyList<bool> heldDice)
        {
            for (var dieIndex = 0; dieIndex < DiceHand.DiceCount; dieIndex++)
            {
                _heldDice[dieIndex] = heldDice[dieIndex];

                if (!heldDice[dieIndex])
                {
                    _dice[dieIndex] = _dieRoller.Roll();
                }
            }

            _rollsMade++;
        }

        private void AdvanceTurn()
        {
            _turnIndex = FindNextPlayerIndex();
            UpdateRound();
            _rollsMade = NoRolls;
            TurnNumber++;
            Array.Clear(_dice, FirstDieIndex, _dice.Length);
            Array.Clear(_heldDice, FirstDieIndex, _heldDice.Length);
            UpdateStatus();
        }

        private int FindNextPlayerIndex()
        {
            int nextIndex = NoPlayerIndex;

            for (var step = 1; step <= _players.Count && nextIndex == NoPlayerIndex; step++)
            {
                int candidate = (_turnIndex + step + _players.Count) % _players.Count;

                if (_players[candidate].CanPlay)
                {
                    nextIndex = candidate;
                }
            }

            return nextIndex;
        }

        private void FinishIfOnePlayerIsLeft()
        {
            Func<GamePlayer, bool> isStillInGame = candidate => !candidate.HasForfeited;
            bool isOnePlayerLeft = _players.Count(isStillInGame) <= LastPlayerCount;

            if (isOnePlayerLeft)
            {
                FinishGame();
            }
        }

        private void FinishGame()
        {
            _turnIndex = NoPlayerIndex;
            _rollsMade = NoRolls;
            TurnNumber++;
            Array.Clear(_dice, FirstDieIndex, _dice.Length);
            Array.Clear(_heldDice, FirstDieIndex, _heldDice.Length);
            IsFinished = true;
        }

        private void UpdateStatus()
        {
            bool isSomeonePresent = _players.Any(player => player.IsPresent);

            if (_turnIndex == NoPlayerIndex && isSomeonePresent)
            {
                IsFinished = true;
            }
        }

        private void SetPresence(string playerId, bool isPresent)
        {
            Func<GamePlayer, bool> isSamePlayerId = candidate => candidate.PlayerId == playerId;
            GamePlayer player = _players.FirstOrDefault(isSamePlayerId);

            if (player != null && !player.HasForfeited && !IsFinished)
            {
                player.IsPresent = isPresent;
                RefreshTurnAfterPresenceChange();
            }
        }

        private void RefreshTurnAfterPresenceChange()
        {
            bool isCurrentPlayerBlocked = _turnIndex != NoPlayerIndex && !_players[_turnIndex].CanPlay;

            if (isCurrentPlayerBlocked || _turnIndex == NoPlayerIndex)
            {
                AdvanceTurn();
            }
        }

        private void RemoveAt(int playerIndex)
        {
            _players.RemoveAt(playerIndex);

            if (playerIndex <= _turnIndex)
            {
                _turnIndex--;
            }
        }

        private bool IsComputerTurn()
        {
            return _turnIndex != NoPlayerIndex && _players[_turnIndex].IsComputer;
        }

        private bool ShouldComputerRoll()
        {
            bool hasRolled = _rollsMade > NoRolls;
            bool hasRollsLeft = _rollsMade < Math.Min(RollsPerTurn, _players[_turnIndex].Skill.MaxRolls);
            bool isWorthKeeping = hasRolled
                && ComputerSkill.IsWorthKeeping(_players[_turnIndex].Card.GetOptions(_dice));
            bool canImprove = hasRollsLeft && !isWorthKeeping;

            return !hasRolled || canImprove;
        }

        private string GetCurrentPlayerId()
        {
            string playerId = string.Empty;

            if (_turnIndex != NoPlayerIndex)
            {
                playerId = _players[_turnIndex].PlayerId;
            }

            return playerId;
        }

        private void UpdateRound()
        {
            if (_turnIndex != NoPlayerIndex)
            {
                int openCount = _players[_turnIndex].Card.GetOpenCategories().Count;
                _round = ScoreCalculator.All.Count - openCount + FirstRound;
            }
        }

        private void FillDice(GameSnapshot snapshot)
        {
            if (_rollsMade > NoRolls)
            {
                foreach (int die in _dice)
                {
                    snapshot.Dice.Add(die);
                }

                foreach (bool isHeld in _heldDice)
                {
                    snapshot.HeldDice.Add(isHeld);
                }

                foreach (ScoreEntry option in _players[_turnIndex].Card.GetOptions(_dice))
                {
                    snapshot.Options.Add(option);
                }
            }
        }

        private void FillPlayers(GameSnapshot snapshot)
        {
            foreach (GamePlayer player in _players)
            {
                snapshot.Players.Add(CreatePlayerSnapshot(player));
            }

            if (IsFinished && !IsAnnulled)
            {
                MarkWinners(snapshot);
                AwardExperience(snapshot);
            }
        }
    }
}
