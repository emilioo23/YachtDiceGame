using System;
using Xunit;
using YachtDice.Server.Logic.Moderation;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Moderation
{
    /// <summary>
    /// Rules of the chat: only the players of the room write, the messages are cleaned before they are sent and the
    /// host is warned once about a player who keeps writing offensive words.
    /// </summary>
    public class ChatRulesTests
    {
        private const int MaxMessageLength = 200;
        private const int LongMessageLength = 250;
        private const char AnyLetter = 'a';
        private const string HostName = "Emilio";
        private const string PlayerName = "Gabriel";
        private const string UnknownPlayerId = "not-a-player";
        private const string UnknownRoomCode = "ZZZZZZ";
        private const string OffensiveWord = "pendejo";
        private const string PoliteMessage = "Buena partida";
        private const string OffensiveMessage = "Eres un pendejo";
        private const string CensoredMessage = "Eres un *******";
        private const string MessageWithManySpaces = "  Buena      partida  ";
        private const string MessageWithLink = "Entra a www.trampas.com";
        private const string MessageWithHiddenLink = "Entra a ***************";

        private readonly RoomManager _rooms;
        private readonly ChatRules _chatRules;
        private readonly RoomMember _host;
        private readonly RoomMember _player;

        /// <summary>
        /// Prepares the rules with a room that has a host and one more player.
        /// </summary>
        public ChatRulesTests()
        {
            var wordFilter = new OffensiveWordFilter(new[] { OffensiveWord });

            _rooms = new RoomManager(new InMemoryAvatarLookup(), wordFilter);
            _chatRules = new ChatRules(_rooms, wordFilter);

            RoomResult createdRoom = _rooms.CreateRoom(HostName);
            RoomResult joinedRoom = _rooms.Join(createdRoom.Room.Code, PlayerName);

            _host = new RoomMember(createdRoom.Room.Code, createdRoom.PlayerId);
            _player = new RoomMember(createdRoom.Room.Code, joinedRoom.PlayerId);
        }

        [Fact]
        public void TryGetWriter_PlayerInsideTheRoom_ReturnsThePlayer()
        {
            _chatRules.TryGetWriter(_player, out RoomPlayer writerResult);

            Assert.Equal(PlayerName, writerResult.DisplayName);
        }

        [Fact]
        public void TryGetWriter_PlayerOutsideTheRoom_ReturnsFalse()
        {
            bool isFound = _chatRules.TryGetWriter(new RoomMember(_host.RoomCode, UnknownPlayerId), out _);

            Assert.False(isFound);
        }

        [Fact]
        public void CleanMessage_ManySpaces_LeavesSingleSpaces()
        {
            string cleanMessageResult = _chatRules.CleanMessage(MessageWithManySpaces);

            Assert.Equal(PoliteMessage, cleanMessageResult);
        }

        [Fact]
        public void CleanMessage_TooLongText_CutsTheMessage()
        {
            string cleanMessageResult = _chatRules.CleanMessage(new string(AnyLetter, LongMessageLength));

            Assert.Equal(MaxMessageLength, cleanMessageResult.Length);
        }

        [Fact]
        public void CleanMessage_OffensiveWord_HidesTheWord()
        {
            string cleanMessageResult = _chatRules.CleanMessage(OffensiveMessage);

            Assert.Equal(CensoredMessage, cleanMessageResult);
        }

        [Fact]
        public void CleanMessage_Link_HidesTheLink()
        {
            string cleanMessageResult = _chatRules.CleanMessage(MessageWithLink);

            Assert.Equal(MessageWithHiddenLink, cleanMessageResult);
        }

        [Fact]
        public void CleanMessage_NullText_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _chatRules.CleanMessage(null));
        }

        [Fact]
        public void RegisterInfraction_SecondOffensiveMessage_DoesNotAskForAWarning()
        {
            _chatRules.RegisterInfraction(_player, OffensiveMessage);

            bool isWarningDue = _chatRules.RegisterInfraction(_player, OffensiveMessage);

            Assert.False(isWarningDue);
        }

        [Fact]
        public void RegisterInfraction_ThirdOffensiveMessage_AsksForAWarning()
        {
            _chatRules.RegisterInfraction(_player, OffensiveMessage);
            _chatRules.RegisterInfraction(_player, OffensiveMessage);

            bool isWarningDue = _chatRules.RegisterInfraction(_player, OffensiveMessage);

            Assert.True(isWarningDue);
        }

        [Fact]
        public void RegisterInfraction_FourthOffensiveMessage_DoesNotAskForAnotherWarning()
        {
            _chatRules.RegisterInfraction(_player, OffensiveMessage);
            _chatRules.RegisterInfraction(_player, OffensiveMessage);
            _chatRules.RegisterInfraction(_player, OffensiveMessage);

            bool isWarningDue = _chatRules.RegisterInfraction(_player, OffensiveMessage);

            Assert.False(isWarningDue);
        }

        [Fact]
        public void RegisterInfraction_PoliteMessageAfterTwoInfractions_IsNotCounted()
        {
            _chatRules.RegisterInfraction(_player, OffensiveMessage);
            _chatRules.RegisterInfraction(_player, OffensiveMessage);

            bool isWarningDue = _chatRules.RegisterInfraction(_player, PoliteMessage);

            Assert.False(isWarningDue);
        }

        [Fact]
        public void TryGetHostToWarn_OffenderIsAnotherPlayer_ReturnsTheHost()
        {
            _chatRules.TryGetHostToWarn(_player, out RoomPlayer hostResult);

            Assert.Equal(HostName, hostResult.DisplayName);
        }

        [Fact]
        public void TryGetHostToWarn_OffenderIsTheHost_ReturnsFalse()
        {
            bool hasHostToWarn = _chatRules.TryGetHostToWarn(_host, out _);

            Assert.False(hasHostToWarn);
        }

        [Fact]
        public void TryGetHostToWarn_UnknownRoom_ReturnsFalse()
        {
            bool hasHostToWarn = _chatRules.TryGetHostToWarn(new RoomMember(UnknownRoomCode, UnknownPlayerId), out _);

            Assert.False(hasHostToWarn);
        }
    }
}