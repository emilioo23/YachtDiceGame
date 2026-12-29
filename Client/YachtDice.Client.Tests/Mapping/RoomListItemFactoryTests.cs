using System.Collections.Generic;
using System.Linq;
using Xunit;
using YachtDice.Client.Logic.Rooms;
using YachtDice.Mapping;
using YachtDice.Resources;
using YachtDice.RoomServiceReference;

namespace YachtDice.Client.Tests.Mapping
{
    /// <summary>
    /// Rows of the list of rooms built from the descriptions sent by the server.
    /// </summary>
    public class RoomListItemFactoryTests
    {
        private const string RoomId = "room-1";
        private const string HostName = "gabrielhernandez";
        private const int TwoPlayers = 2;
        private const int FourPlayers = 4;

        private const string HostInitial = "G";

        [Fact]
        public void Create_RoomWithFreeSeats_ReturnsTheRowWithTheDataOfTheRoom()
        {
            RoomSummary summary = CreateSummary(TwoPlayers, FourPlayers, false);
            RoomListItem itemExpected = CreateExpectedItem(summary, true);

            RoomListItem itemResult = CreateItem(summary);

            Assert.Equivalent(itemExpected, itemResult);
        }

        [Fact]
        public void Create_FullRoom_ReturnsTheRowWithoutSpace()
        {
            RoomSummary summary = CreateSummary(FourPlayers, FourPlayers, false);
            RoomListItem itemExpected = CreateExpectedItem(summary, false);

            RoomListItem itemResult = CreateItem(summary);

            Assert.Equivalent(itemExpected, itemResult);
        }

        [Fact]
        public void Create_PrivateRoom_ReturnsTheRowWithThePrivateText()
        {
            RoomSummary summary = CreateSummary(TwoPlayers, FourPlayers, true);
            RoomListItem itemExpected = CreateExpectedItem(summary, true);

            RoomListItem itemResult = CreateItem(summary);

            Assert.Equivalent(itemExpected, itemResult);
        }

        private static RoomListItem CreateExpectedItem(RoomSummary summary, bool hasSpace)
        {
            var roomItem = new RoomListItem
            {
                RoomId = RoomId,
                HostName = HostName,
                Initial = HostInitial,
                Title = string.Format(Strings.Rooms_TitleFormat, HostName),
                Details = string.Format(
                    Strings.Rooms_DetailsFormat,
                    summary.PlayerCount,
                    summary.MaxPlayers,
                    Strings.Lobby_Mode1MinuteTitle),
                PrivacyText = summary.IsPrivate ? Strings.Lobby_OptionPrivate : Strings.Lobby_OptionPublic,
                IsPrivate = summary.IsPrivate,
                HasSpace = hasSpace
            };
            return roomItem;
        }

        private static RoomSummary CreateSummary(int playerCount, int maxPlayers, bool isPrivate)
        {
            return new RoomSummary
            {
                RoomId = RoomId,
                HostName = HostName,
                PlayerCount = playerCount,
                MaxPlayers = maxPlayers,
                IsPrivate = isPrivate,
                Speed = GameSpeed.Normal
            };
        }

        private static RoomListItem CreateItem(RoomSummary summary)
        {
            RoomSummary[] summaries = { summary };

            List<RoomListItem> roomItems = RoomListItemFactory.Create(summaries);

            return roomItems.Single();
        }
    }
}
