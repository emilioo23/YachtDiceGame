using System;
using System.Collections.Generic;
using Xunit;
using YachtDice.Mapping;
using YachtDice.Models;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Mapping
{
    /// <summary>
    /// Rows of the lists of friends shown in the menu.
    /// </summary>
    public class FriendItemFactoryTests
    {
        private const string GabrielName = "gabrielhernande";
        private const string EmilioName = "Emilio23";
        private const string DanielName = "DanielPL";
        private const string LowerCaseEmilioName = "emilio23";
        private const string GabrielInitial = "G";
        private const string EmilioInitial = "E";
        private const string DanielInitial = "D";
        private const string AnyStatus = "Status";
        private const int GabrielAvatarId = 3;
        private const int EmilioAvatarId = 5;
        private const int DanielAvatarId = 7;

        private readonly string[] _friendNames = { DanielName, GabrielName, EmilioName };
        private readonly string[] _onlineNames = { LowerCaseEmilioName };
        private readonly FriendPresence _anyPresence = new FriendPresence(AnyStatus, true);
        private readonly Dictionary<string, int> _friends =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { DanielName, DanielAvatarId },
                { GabrielName, GabrielAvatarId },
                { EmilioName, EmilioAvatarId }
            };

        private static FriendPresence OnlinePresence =>
            new FriendPresence(Strings.MainMenu_Friends_StatusOnline, true);

        private static FriendPresence OfflinePresence =>
            new FriendPresence(Strings.MainMenu_Friends_StatusOffline, false);

        [Fact]
        public void Create_UnsortedNames_ReturnsThemOrderedByName()
        {
            FriendItem[] itemsExpected =
            {
                CreateItem(DanielName, DanielInitial, _anyPresence),
                CreateItem(EmilioName, EmilioInitial, _anyPresence),
                CreateItem(GabrielName, GabrielInitial, _anyPresence)
            };

            List<FriendItem> itemsResult = FriendItemFactory.Create(_friendNames, _anyPresence);

            Assert.Equivalent(itemsExpected, itemsResult, strict: true);
        }

        [Fact]
        public void Create_Name_ShowsItsInitial()
        {
            string[] names = { GabrielName };
            FriendItem[] itemsExpected = { CreateItem(GabrielName, GabrielInitial, _anyPresence) };

            List<FriendItem> itemsResult = FriendItemFactory.Create(names, _anyPresence);

            Assert.Equivalent(itemsExpected, itemsResult, strict: true);
        }

        [Fact]
        public void CreateOnline_OnlineNameWithOtherCase_ReturnsOnlyThatFriend()
        {
            FriendItem emilio = CreateItem(EmilioName, EmilioInitial, OnlinePresence);
            emilio.AvatarId = EmilioAvatarId;
            FriendItem[] itemsExpected = { emilio };

            List<FriendItem> itemsResult = FriendItemFactory.CreateOnline(_friends, _onlineNames);

            Assert.Equivalent(itemsExpected, itemsResult, strict: true);
        }

        [Fact]
        public void CreateOffline_OneFriendOnline_ReturnsTheOtherFriends()
        {
            FriendItem gabriel = CreateItem(GabrielName, GabrielInitial, OfflinePresence);
            FriendItem daniel = CreateItem(DanielName, DanielInitial, OfflinePresence);
            gabriel.AvatarId = GabrielAvatarId;
            daniel.AvatarId = DanielAvatarId;
            FriendItem[] itemsExpected = { daniel, gabriel };

            List<FriendItem> itemsResult = FriendItemFactory.CreateOffline(_friends, _onlineNames);

            Assert.Equivalent(itemsExpected, itemsResult, strict: true);
        }

        [Fact]
        public void CreateOnline_FriendWithAvatar_ShowsThatAvatar()
        {
            List<FriendItem> friendItems = FriendItemFactory.CreateOnline(_friends, _onlineNames);

            Assert.Equal(EmilioAvatarId, friendItems[0].AvatarId);
        }

        [Fact]
        public void CreateOffline_EveryoneOnline_ReturnsNoFriends()
        {
            string[] everyoneOnline = { GabrielName, EmilioName, DanielName };

            List<FriendItem> friendItems = FriendItemFactory.CreateOffline(_friends, everyoneOnline);

            Assert.Empty(friendItems);
        }

        [Fact]
        public void Create_RequestWithoutAvatar_LeavesTheAvatarUnknown()
        {
            const int UnknownAvatarId = 0;
            string[] names = { GabrielName };

            List<FriendItem> friendItems = FriendItemFactory.Create(names, _anyPresence);

            Assert.Equal(UnknownAvatarId, friendItems[0].AvatarId);
        }

        private static FriendItem CreateItem(string name, string initial, FriendPresence presence)
        {
            var friendItem = new FriendItem
            {
                Name = name,
                Initial = initial,
                Status = presence.Status,
                IsOnline = presence.IsOnline
            };
            return friendItem;
        }
    }
}
