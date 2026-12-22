using Xunit;
using YachtDice.Server.Logic.Game;

namespace YachtDice.Server.Tests.Game
{
    /// <summary>
    /// What the copy of a game says when its result could not be saved, and whether another player is still
    /// in the game.
    /// </summary>
    public class GameSnapshotTests
    {
        private const string PlayerId = "player-a";
        private const string PlayerName = "Emilio";
        private const string OtherPlayerId = "player-b";
        private const string OtherPlayerName = "Gabriel";
        private const int ExperienceGained = 280;
        private const int NoExperience = 0;

        [Fact]
        public void IsAnyoneElsePresent_OtherPlayerIsPresent_ReturnsTrue()
        {
            var snapshot = new GameSnapshot();

            snapshot.Players.Add(new PlayerSnapshot(PlayerId, PlayerName, false));
            snapshot.Players.Add(new PlayerSnapshot(OtherPlayerId, OtherPlayerName, true));

            bool isPresentResult = snapshot.IsAnyoneElsePresent(PlayerId);

            Assert.True(isPresentResult);
        }

        [Fact]
        public void IsAnyoneElsePresent_OtherPlayerIsAbsent_ReturnsFalse()
        {
            var snapshot = new GameSnapshot();

            snapshot.Players.Add(new PlayerSnapshot(PlayerId, PlayerName, false));
            snapshot.Players.Add(new PlayerSnapshot(OtherPlayerId, OtherPlayerName, false));

            bool isPresentResult = snapshot.IsAnyoneElsePresent(PlayerId);

            Assert.False(isPresentResult);
        }

        [Fact]
        public void IsAnyoneElsePresent_OnlyTheGivenPlayerIsPresent_ReturnsFalse()
        {
            var snapshot = new GameSnapshot();

            snapshot.Players.Add(new PlayerSnapshot(PlayerId, PlayerName, true));
            snapshot.Players.Add(new PlayerSnapshot(OtherPlayerId, OtherPlayerName, false));

            bool isPresentResult = snapshot.IsAnyoneElsePresent(PlayerId);

            Assert.False(isPresentResult);
        }

        [Fact]
        public void IsAnyoneElsePresent_OtherPlayerForfeited_ReturnsFalse()
        {
            var snapshot = new GameSnapshot();

            snapshot.Players.Add(new PlayerSnapshot(PlayerId, PlayerName, false));
            snapshot.Players.Add(new PlayerSnapshot(OtherPlayerId, OtherPlayerName, true) { HasForfeited = true });

            bool isPresentResult = snapshot.IsAnyoneElsePresent(PlayerId);

            Assert.False(isPresentResult);
        }

        [Fact]
        public void MarkResultNotSaved_PlayerWithExperience_TakesAwayTheExperienceAndMarksTheFailure()
        {
            var snapshotResult = new GameSnapshot();
            var player = new PlayerSnapshot(PlayerId, PlayerName, true) { ExperienceGained = ExperienceGained };

            snapshotResult.Players.Add(player);
            var snapshotExpected = new
            {
                HasResultSaveFailed = true,
                Players = new[] { new { ExperienceGained = NoExperience } }
            };

            snapshotResult.MarkResultNotSaved();

            Assert.Equivalent(snapshotExpected, snapshotResult);
        }
    }
}
