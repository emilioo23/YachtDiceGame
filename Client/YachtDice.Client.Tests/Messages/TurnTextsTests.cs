using System.Globalization;
using Xunit;
using YachtDice.Client.Logic.Game;
using YachtDice.GameServiceReference;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Texts that tell the player whose turn it is and what can be done in it.
    /// </summary>
    public class TurnTextsTests
    {
        private const string PlayerId = "emilio-id";
        private const string PlayerName = "Emilio23";
        private const int NoRolls = 0;
        private const int OneRoll = 1;

        [Theory]
        [InlineData(TurnPhase.Finished, nameof(Strings.Game_Topbar_GameOver))]
        [InlineData(TurnPhase.Paused, nameof(Strings.Game_Topbar_Paused))]
        [InlineData(TurnPhase.LocalTurn, nameof(Strings.Game_Topbar_YourTurn))]
        public void GetTurnText_PhaseWithoutName_ReturnsItsText(TurnPhase phase, string resourceKey)
        {
            string textExpected = Strings.ResourceManager.GetString(resourceKey, Strings.Culture);

            string textResult = TurnTexts.GetTurnText(CreateState(TurnTexts.MaxRolls), phase);

            Assert.Equal(textExpected, textResult);
        }

        [Fact]
        public void GetTurnText_OpponentTurn_NamesTheOpponent()
        {
            string textExpected = string.Format(Strings.Game_Topbar_TurnOf, PlayerName);

            string textResult = TurnTexts.GetTurnText(CreateState(TurnTexts.MaxRolls), TurnPhase.OpponentTurn);

            Assert.Equal(textExpected, textResult);
        }

        [Theory]
        [InlineData(TurnTexts.MaxRolls, nameof(Strings.Game_Dice_HintPress))]
        [InlineData(OneRoll, nameof(Strings.Game_Dice_HintChoose))]
        [InlineData(NoRolls, nameof(Strings.Game_Dice_HintPickBox))]
        public void GetHintText_LocalTurn_TellsTheNextMove(int rollsLeft, string resourceKey)
        {
            string textExpected = Strings.ResourceManager.GetString(resourceKey, Strings.Culture);

            string textResult = TurnTexts.GetHintText(CreateState(rollsLeft), TurnPhase.LocalTurn);

            Assert.Equal(textExpected, textResult);
        }

        [Fact]
        public void GetHintText_OpponentTurn_NamesTheOpponent()
        {
            string textExpected = string.Format(Strings.Game_Dice_HintOpponent, PlayerName);

            string textResult = TurnTexts.GetHintText(CreateState(TurnTexts.MaxRolls), TurnPhase.OpponentTurn);

            Assert.Equal(textExpected, textResult);
        }

        [Fact]
        public void GetHintText_FinishedGame_ReturnsAnEmptyText()
        {
            string textResult = TurnTexts.GetHintText(CreateState(NoRolls), TurnPhase.Finished);

            Assert.Empty(textResult);
        }

        private static GameState CreateState(int rollsLeft)
        {
            var player = new PlayerScorecard { PlayerId = PlayerId, Name = PlayerName };

            return new GameState { CurrentPlayerId = PlayerId, RollsLeft = rollsLeft, Players = new[] { player } };
        }
    }
}
