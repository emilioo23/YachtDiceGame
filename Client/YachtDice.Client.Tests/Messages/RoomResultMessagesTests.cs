using Xunit;
using YachtDice.Messages;
using YachtDice.Resources;
using YachtDice.RoomServiceReference;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages shown when the server rejects an action of a room.
    /// </summary>
    public class RoomResultMessagesTests
    {
        private const int UnknownCode = 99;

        [Fact]
        public void GetMessage_RoomFull_ReturnsTheFullRoomMessage()
        {
            string messageResult = RoomResultMessages.GetMessage(RoomResultCode.RoomFull);

            Assert.Equal(Strings.Lobby_Result_RoomFull, messageResult);
        }

        [Fact]
        public void GetMessage_InvalidAccessCode_ReturnsTheCodeMessage()
        {
            string messageResult = RoomResultMessages.GetMessage(RoomResultCode.InvalidAccessCode);

            Assert.Equal(Strings.Lobby_Result_InvalidAccessCode, messageResult);
        }

        [Fact]
        public void GetMessage_UnknownCode_ReturnsTheUnexpectedError()
        {
            var unknownCode = (RoomResultCode)UnknownCode;

            string messageResult = RoomResultMessages.GetMessage(unknownCode);

            Assert.Equal(Strings.Dialogs_UnexpectedError, messageResult);
        }

        [Fact]
        public void GetMessage_RoomNotFound_ReturnsTheMessageOfThatResult()
        {
            string messageResult = RoomResultMessages.GetMessage(RoomResultCode.RoomNotFound);

            Assert.Equal(Strings.Lobby_Result_RoomNotFound, messageResult);
        }

        [Fact]
        public void GetMessage_GameAlreadyStarted_ReturnsTheMessageOfThatResult()
        {
            string messageResult = RoomResultMessages.GetMessage(RoomResultCode.GameAlreadyStarted);

            Assert.Equal(Strings.Lobby_Result_GameAlreadyStarted, messageResult);
        }

        [Fact]
        public void GetMessage_NotHost_ReturnsTheMessageOfThatResult()
        {
            string messageResult = RoomResultMessages.GetMessage(RoomResultCode.NotHost);

            Assert.Equal(Strings.Lobby_Result_NotHost, messageResult);
        }

        [Fact]
        public void GetMessage_NotEnoughPlayers_ReturnsTheMessageOfThatResult()
        {
            string messageResult = RoomResultMessages.GetMessage(RoomResultCode.NotEnoughPlayers);

            Assert.Equal(Strings.Lobby_Result_NotEnoughPlayers, messageResult);
        }

        [Fact]
        public void GetMessage_InvalidSettings_ReturnsTheMessageOfThatResult()
        {
            string messageResult = RoomResultMessages.GetMessage(RoomResultCode.InvalidSettings);

            Assert.Equal(Strings.Lobby_Result_InvalidSettings, messageResult);
        }

        [Fact]
        public void GetMessage_PlayerNotFound_ReturnsTheMessageOfThatResult()
        {
            string messageResult = RoomResultMessages.GetMessage(RoomResultCode.PlayerNotFound);

            Assert.Equal(Strings.Lobby_Result_PlayerNotFound, messageResult);
        }
    }
}
