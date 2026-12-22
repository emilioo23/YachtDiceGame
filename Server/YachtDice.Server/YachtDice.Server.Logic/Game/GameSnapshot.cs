using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// A copy of the state of a game, safe to read outside the lock of the game manager.
    /// </summary>
    public sealed class GameSnapshot
    {
        private const int NoExperience = 0;

        /// <summary>
        /// Initializes an empty snapshot.
        /// </summary>
        public GameSnapshot()
        {
            CurrentPlayerId = string.Empty;
            Dice = new List<int>();
            HeldDice = new List<bool>();
            Players = new List<PlayerSnapshot>();
            Options = new List<ScoreEntry>();
            RoomCode = string.Empty;
        }

        /// <summary>
        /// Gets or sets the code of the room of the game. It is only filled in for a game that was saved before
        /// the server stopped, with the same code that the players used before the restart.
        /// </summary>
        public string RoomCode { get; set; }

        /// <summary>
        /// Gets or sets the settings of the room of the game. It is only filled in for a game that was saved
        /// before the server stopped.
        /// </summary>
        public RoomSettings Settings { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game already ended.
        /// </summary>
        public bool IsFinished { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game was cancelled, so it ended without a winner.
        /// </summary>
        public bool IsAnnulled { get; set; }

        /// <summary>
        /// Gets or sets the number of the snapshot. It grows every time a snapshot of the same game is made,
        /// so a client can tell which of two snapshots is the newest.
        /// </summary>
        public int Version { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the player whose turn it is. It is empty when nobody can play.
        /// </summary>
        public string CurrentPlayerId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the turn belongs to a computer player.
        /// </summary>
        public bool IsComputerTurn { get; set; }

        /// <summary>
        /// Gets or sets the number of the turn. It grows each time the turn passes to another player.
        /// </summary>
        public int TurnNumber { get; set; }

        /// <summary>
        /// Gets or sets the round of the player whose turn it is, from one to twelve.
        /// </summary>
        public int Round { get; set; }

        /// <summary>
        /// Gets or sets how many rolls the current player has left in the turn.
        /// </summary>
        public int RollsLeft { get; set; }

        /// <summary>
        /// Gets or sets the seconds that a player has to finish the turn.
        /// </summary>
        public int TurnSeconds { get; set; }

        /// <summary>
        /// Gets the values of the dice. It is empty until the current player rolls.
        /// </summary>
        public IList<int> Dice { get; }

        /// <summary>
        /// Gets which dice the current player held in the last roll.
        /// </summary>
        public IList<bool> HeldDice { get; }

        /// <summary>
        /// Gets the players, in the order of the turns.
        /// </summary>
        public IList<PlayerSnapshot> Players { get; }

        /// <summary>
        /// Gets the boxes that the current player can choose with the current dice.
        /// </summary>
        public IList<ScoreEntry> Options { get; }

        /// <summary>
        /// Gets a value indicating whether the result of the finished game could not be saved. When it is
        /// true, nobody earned experience in the game.
        /// </summary>
        public bool HasResultSaveFailed { get; private set; }

        /// <summary>
        /// Tells whether a player other than the given one is still connected to the game and has not lost it
        /// for leaving.
        /// </summary>
        /// <param name="playerId">Identifier of the player who is left out of the search.</param>
        /// <returns>True if another player is still present in the game.</returns>
        public bool IsAnyoneElsePresent(string playerId)
        {
            Func<PlayerSnapshot, bool> isOtherPresentPlayer =
                player => player.PlayerId != playerId && player.IsPresent && !player.HasForfeited;

            return Players.Any(isOtherPresentPlayer);
        }

        /// <summary>
        /// Marks that the result of the game could not be saved, and takes away the experience of the players
        /// because it was not added to their accounts.
        /// </summary>
        public void MarkResultNotSaved()
        {
            HasResultSaveFailed = true;

            foreach (PlayerSnapshot player in Players)
            {
                player.ExperienceGained = NoExperience;
            }
        }
    }
}
