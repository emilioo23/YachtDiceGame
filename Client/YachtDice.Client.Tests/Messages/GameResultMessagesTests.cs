using Xunit;
using YachtDice.GameServiceReference;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages shown when the server rejects an action of the game.
    /// </summary>
    public class GameResultMessagesTests
    {
        private const int UnknownCode = 99;

        [Fact]
        public void GetMessage_NotYourTurn_ReturnsTheTurnMessage()
        {
            string messageResult = GameResultMessages.GetMessage(GameResultCode.NotYourTurn);

            Assert.Equal(Strings.Game_Result_NotYourTurn, messageResult);
        }

        [Fact]
        public void GetMessage_MustRollFirst_ReturnsTheRollHint()
        {
            string messageResult = GameResultMessages.GetMessage(GameResultCode.MustRollFirst);

            Assert.Equal(Strings.Game_Dice_HintPress, messageResult);
        }

        [Fact]
        public void GetMessage_UnknownCode_ReturnsTheUnexpectedError()
        {
            var unknownCode = (GameResultCode)UnknownCode;

            string messageResult = GameResultMessages.GetMessage(unknownCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetMessage_GameNotFound_ReturnsTheMessageOfThatResult()
        {
            string messageResult = GameResultMessages.GetMessage(GameResultCode.GameNotFound);

            Assert.Equal(Strings.Game_Result_GameNotFound, messageResult);
        }

        [Fact]
        public void GetMessage_PlayerNotInGame_ReturnsTheMessageOfThatResult()
        {
            string messageResult = GameResultMessages.GetMessage(GameResultCode.PlayerNotInGame);

            Assert.Equal(Strings.Game_Result_PlayerNotInGame, messageResult);
        }

        [Fact]
        public void GetMessage_GameFinished_ReturnsTheMessageOfThatResult()
        {
            string messageResult = GameResultMessages.GetMessage(GameResultCode.GameFinished);

            Assert.Equal(Strings.Game_Result_GameFinished, messageResult);
        }

        [Fact]
        public void GetMessage_NoRollsLeft_ReturnsTheMessageOfThatResult()
        {
            string messageResult = GameResultMessages.GetMessage(GameResultCode.NoRollsLeft);

            Assert.Equal(Strings.Game_Result_NoRollsLeft, messageResult);
        }

        [Fact]
        public void GetMessage_CategoryFilled_ReturnsTheMessageOfThatResult()
        {
            string messageResult = GameResultMessages.GetMessage(GameResultCode.CategoryFilled);

            Assert.Equal(Strings.Game_Result_CategoryFilled, messageResult);
        }

        [Fact]
        public void GetMessage_CategoryNotAllowed_ReturnsTheMessageOfThatResult()
        {
            string messageResult = GameResultMessages.GetMessage(GameResultCode.CategoryNotAllowed);

            Assert.Equal(Strings.Game_Result_CategoryNotAllowed, messageResult);
        }
    }
}
