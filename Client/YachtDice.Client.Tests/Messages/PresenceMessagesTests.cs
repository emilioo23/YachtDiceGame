using Xunit;
using YachtDice.Messages;
using YachtDice.Resources;
using YachtDice.RoomServiceReference;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Notices written in the chat when a player leaves or comes back to a match.
    /// </summary>
    public class PresenceMessagesTests
    {
        private const string PlayerName = "Emilio23";
        private const int UnknownEvent = 99;
        private const string NameWithBraces = "{0}";

        [Fact]
        public void GetDepartureMessage_PlayerKicked_ReturnsTheKickedNotice()
        {
            string messageResult = PresenceMessages.GetDepartureMessage(RoomEventType.PlayerKicked, PlayerName);

            Assert.Equal(string.Format(Strings.Game_Chat_PlayerKicked, PlayerName), messageResult);
        }

        [Fact]
        public void GetDepartureMessage_PlayerDisconnected_ReturnsTheLeftNotice()
        {
            string messageResult = PresenceMessages.GetDepartureMessage(RoomEventType.PlayerDisconnected, PlayerName);

            Assert.Equal(string.Format(Strings.Game_Chat_PlayerLeft, PlayerName), messageResult);
        }

        [Fact]
        public void GetReturnMessage_PlayerName_ReturnsTheReturnNotice()
        {
            string messageResult = PresenceMessages.GetReturnMessage(PlayerName);

            Assert.Equal(string.Format(Strings.Game_Chat_PlayerReturned, PlayerName), messageResult);
        }

        [Fact]
        public void GetDepartureMessage_EventOutsideTheList_ReturnsTheLeftNotice()
        {
            var unknownEvent = (RoomEventType)UnknownEvent;

            string messageResult = PresenceMessages.GetDepartureMessage(unknownEvent, PlayerName);

            Assert.Equal(string.Format(Strings.Game_Chat_PlayerLeft, PlayerName), messageResult);
        }

        [Fact]
        public void GetDepartureMessage_KickedWithoutName_UsesAnEmptyName()
        {
            string messageResult = PresenceMessages.GetDepartureMessage(RoomEventType.PlayerKicked, string.Empty);

            Assert.Equal(string.Format(Strings.Game_Chat_PlayerKicked, string.Empty), messageResult);
        }

        [Fact]
        public void GetDepartureMessage_NullName_UsesAnEmptyName()
        {
            string messageResult = PresenceMessages.GetDepartureMessage(RoomEventType.PlayerDisconnected, null);

            Assert.Equal(string.Format(Strings.Game_Chat_PlayerLeft, string.Empty), messageResult);
        }

        [Fact]
        public void GetReturnMessage_EmptyName_UsesAnEmptyName()
        {
            string messageResult = PresenceMessages.GetReturnMessage(string.Empty);

            Assert.Equal(string.Format(Strings.Game_Chat_PlayerReturned, string.Empty), messageResult);
        }

        [Fact]
        public void GetReturnMessage_NameWithBraces_KeepsTheNameAsWritten()
        {
            string messageResult = PresenceMessages.GetReturnMessage(NameWithBraces);

            Assert.Equal(string.Format(Strings.Game_Chat_PlayerReturned, NameWithBraces), messageResult);
        }
    }
}
