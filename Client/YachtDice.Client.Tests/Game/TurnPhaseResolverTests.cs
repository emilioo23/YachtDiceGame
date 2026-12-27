using Xunit;
using YachtDice.Client.Logic.Game;

namespace YachtDice.Client.Tests.Game
{
    /// <summary>
    /// Phase and hint of the turn that the game window shows.
    /// </summary>
    public class TurnPhaseResolverTests
    {
        private const int MaxRolls = 3;
        private const string LocalPlayerId = "a";
        private const string OtherPlayerId = "b";

        [Fact]
        public void ResolvePhase_FinishedGame_ReturnsFinished()
        {
            TurnPhase phaseResult = TurnPhaseResolver.ResolvePhase(true, LocalPlayerId, LocalPlayerId);

            Assert.Equal(TurnPhase.Finished, phaseResult);
        }

        [Fact]
        public void ResolvePhase_NobodyInTurn_ReturnsPaused()
        {
            TurnPhase phaseResult = TurnPhaseResolver.ResolvePhase(false, string.Empty, LocalPlayerId);

            Assert.Equal(TurnPhase.Paused, phaseResult);
        }

        [Fact]
        public void ResolvePhase_LocalPlayerInTurn_ReturnsLocalTurn()
        {
            TurnPhase phaseResult = TurnPhaseResolver.ResolvePhase(false, LocalPlayerId, LocalPlayerId);

            Assert.Equal(TurnPhase.LocalTurn, phaseResult);
        }

        [Fact]
        public void ResolvePhase_OtherPlayerInTurn_ReturnsOpponentTurn()
        {
            TurnPhase phaseResult = TurnPhaseResolver.ResolvePhase(false, OtherPlayerId, LocalPlayerId);

            Assert.Equal(TurnPhase.OpponentTurn, phaseResult);
        }

        [Theory]
        [InlineData(3, TurnHint.PressRoll)]
        [InlineData(2, TurnHint.ChooseOrRoll)]
        [InlineData(1, TurnHint.ChooseOrRoll)]
        [InlineData(0, TurnHint.PickBox)]
        public void ResolveHint_LocalTurn_ReturnsHintOfTheMoment(int rollsLeft, TurnHint hintExpected)
        {
            TurnHint hintResult = TurnPhaseResolver.ResolveHint(TurnPhase.LocalTurn, rollsLeft, MaxRolls);

            Assert.Equal(hintExpected, hintResult);
        }

        [Fact]
        public void ResolveHint_OpponentTurn_ReturnsWaitOpponent()
        {
            TurnHint hintResult = TurnPhaseResolver.ResolveHint(TurnPhase.OpponentTurn, MaxRolls, MaxRolls);

            Assert.Equal(TurnHint.WaitOpponent, hintResult);
        }

        [Fact]
        public void ResolveHint_PausedGame_ReturnsNone()
        {
            TurnHint hintResult = TurnPhaseResolver.ResolveHint(TurnPhase.Paused, MaxRolls, MaxRolls);

            Assert.Equal(TurnHint.None, hintResult);
        }
    }
}
