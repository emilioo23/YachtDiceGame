using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using YachtDice.Server.Data;
using YachtDice.Server.Logic.Avatars;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Avatars
{
    /// <summary>
    /// Tests of the avatars and the catalog of unlockable avatars.
    /// </summary>
    public class AvatarServiceTests
    {
        private const string PlayerName = "Emilio";
        private const string UnknownName = "Nobody";
        private const string BlankName = "  ";
        private const int PlayerId = 1;
        private const int PlayerLevel = 5;
        private const int PlayerExperience = 420;
        private const int CurrentAvatarId = 2;
        private const int UnlockedAvatarId = 6;
        private const int LockedAvatarId = 8;
        private const int UnknownAvatarId = 9999;
        private const int NewPlayerLevel = 1;
        private const int GuestLevel = 0;
        private const string NoFlagCode = "";
        private const int NoExperience = 0;
        private const int NegativeExperience = -1;
        private const int FirstLevel = 1;
        private const int SecondLevelExperience = 100;
        private const int ThirdLevelExperience = 200;
        private const int FourthLevelExperience = 300;
        private const int FifthLevelExperience = 400;
        private const int SixthLevelExperience = 500;
        private const int MinimumFreeAvatars = 4;
        private const int FirstAvatarPosition = 0;
        private const int LastLevelOfTheGame = 20;

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly AvatarService _service;

        /// <summary>
        /// Prepares the service with a player of level five who uses the second avatar.
        /// </summary>
        public AvatarServiceTests()
        {
            _service = new AvatarService(_players, CreateLevelTable());
            AddPlayer();
        }

        [Fact]
        public void Constructor_NullRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new AvatarService(null, CreateLevelTable()));
        }

        [Fact]
        public void Constructor_NullLevelTable_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new AvatarService(_players, null));
        }

        [Fact]
        public void GetLevel_RegisteredPlayer_ReturnsTheLevelOfThePlayer()
        {
            int levelResult = _service.GetLevel(PlayerName);

            Assert.Equal(PlayerLevel, levelResult);
        }

        [Fact]
        public void GetLevel_NegativeExperience_ReturnsTheFirstLevel()
        {
            _players.Players.Single().XP = NegativeExperience;

            int levelResult = _service.GetLevel(PlayerName);

            Assert.Equal(FirstLevel, levelResult);
        }

        [Fact]
        public void GetLevel_Guest_ReturnsZero()
        {
            int levelResult = _service.GetLevel(UnknownName);

            Assert.Equal(GuestLevel, levelResult);
        }

        [Fact]
        public void GetAvatarId_RegisteredPlayer_ReturnsTheAvatarOfThePlayer()
        {
            int avatarIdResult = _service.GetAvatarId(PlayerName);

            Assert.Equal(CurrentAvatarId, avatarIdResult);
        }

        [Fact]
        public void GetAvatarId_UnknownPlayer_ReturnsTheDefaultAvatar()
        {
            int avatarIdResult = _service.GetAvatarId(UnknownName);

            Assert.Equal(AvatarService.DefaultAvatarId, avatarIdResult);
        }

        [Fact]
        public void GetAvatarId_BlankName_ReturnsTheDefaultAvatar()
        {
            int avatarIdResult = _service.GetAvatarId(BlankName);

            Assert.Equal(AvatarService.DefaultAvatarId, avatarIdResult);
        }

        [Fact]
        public void GetProfile_RegisteredPlayer_ReturnsAvatarLevelAndExperience()
        {
            var profileExpected = new PlayerProfile
            {
                AvatarId = CurrentAvatarId,
                Level = PlayerLevel,
                Experience = PlayerExperience,
                LevelStartExperience = FifthLevelExperience,
                NextLevelExperience = SixthLevelExperience,
                FlagCode = NoFlagCode
            };

            PlayerProfile profileResult = _service.GetProfile(PlayerName);

            Assert.Equivalent(profileExpected, profileResult);
        }

        [Fact]
        public void GetProfile_UnknownPlayer_ReturnsTheProfileOfANewPlayer()
        {
            var profileExpected = new PlayerProfile
            {
                AvatarId = AvatarService.DefaultAvatarId,
                Level = NewPlayerLevel,
                Experience = NoExperience,
                LevelStartExperience = NoExperience,
                NextLevelExperience = SecondLevelExperience,
                FlagCode = NoFlagCode
            };

            PlayerProfile profileResult = _service.GetProfile(UnknownName);

            Assert.Equivalent(profileExpected, profileResult);
        }

        [Fact]
        public void ChangeAvatar_UnlockedAvatar_ReturnsSuccess()
        {
            AvatarChangeStatus statusResult = _service.ChangeAvatar(PlayerName, UnlockedAvatarId);

            Assert.Equal(AvatarChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeAvatar_UnlockedAvatar_SavesTheNewAvatar()
        {
            Player savedPlayerExpected = CreatePlayer(UnlockedAvatarId);

            _service.ChangeAvatar(PlayerName, UnlockedAvatarId);

            Player savedPlayerResult = _players.Players.Single();

            Assert.Equivalent(savedPlayerExpected, savedPlayerResult);
        }

        [Fact]
        public void ChangeAvatar_LockedAvatar_ReturnsAvatarLocked()
        {
            AvatarChangeStatus statusResult = _service.ChangeAvatar(PlayerName, LockedAvatarId);

            Assert.Equal(AvatarChangeStatus.AvatarLocked, statusResult);
        }

        [Theory]
        [InlineData(LockedAvatarId)]
        [InlineData(UnknownAvatarId)]
        public void ChangeAvatar_AvatarThatCannotBeChosen_KeepsTheCurrentOne(int avatarId)
        {
            Player savedPlayerExpected = CreatePlayer(CurrentAvatarId);

            _service.ChangeAvatar(PlayerName, avatarId);

            Player savedPlayerResult = _players.Players.Single();

            Assert.Equivalent(savedPlayerExpected, savedPlayerResult);
        }

        [Fact]
        public void ChangeAvatar_ExperienceThatReachesTheRequiredLevel_UnlocksTheAvatar()
        {
            AvatarService.TryFind(UnlockedAvatarId, out UnlockableAvatar avatar);
            _players.Players.Single().XP = CreateLevelTable().GetLevelStart(avatar.RequiredLevel);

            AvatarChangeStatus statusResult = _service.ChangeAvatar(PlayerName, UnlockedAvatarId);

            Assert.Equal(AvatarChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeAvatar_PlayerWithoutExperience_IsTreatedAsLevelOne()
        {
            _players.Players.Single().XP = null;

            AvatarChangeStatus statusResult = _service.ChangeAvatar(PlayerName, UnlockedAvatarId);

            Assert.Equal(AvatarChangeStatus.AvatarLocked, statusResult);
        }

        [Fact]
        public void ChangeAvatar_UnknownAvatar_ReturnsAvatarNotFound()
        {
            AvatarChangeStatus statusResult = _service.ChangeAvatar(PlayerName, UnknownAvatarId);

            Assert.Equal(AvatarChangeStatus.AvatarNotFound, statusResult);
        }

        [Fact]
        public void ChangeAvatar_UnknownPlayer_ReturnsPlayerNotFound()
        {
            AvatarChangeStatus statusResult = _service.ChangeAvatar(UnknownName, CurrentAvatarId);

            Assert.Equal(AvatarChangeStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void TryFind_DefaultAvatar_IsFreeForANewPlayer()
        {
            var searchExpected = new { IsFound = true, IsFree = true };

            bool isFound = AvatarService.TryFind(AvatarService.DefaultAvatarId, out UnlockableAvatar avatar);

            var searchResult = new { IsFound = isFound, IsFree = avatar.RequiredLevel <= NewPlayerLevel };
            Assert.Equal(searchExpected, searchResult);
        }

        [Fact]
        public void TryFind_UnknownIdentifier_ReturnsFalse()
        {
            var searchExpected = new { IsFound = false, HasAvatar = false };

            bool isFound = AvatarService.TryFind(UnknownAvatarId, out UnlockableAvatar avatar);

            var searchResult = new { IsFound = isFound, HasAvatar = avatar != null };
            Assert.Equal(searchExpected, searchResult);
        }

        [Fact]
        public void GetAll_Always_HasSeveralAvatarsThatAreFreeForANewPlayer()
        {
            Func<UnlockableAvatar, bool> isAvailableForNewPlayer = avatar => avatar.RequiredLevel <= NewPlayerLevel;
            int freeAvatars = _service.GetAll().Count(isAvailableForNewPlayer);

            Assert.True(freeAvatars >= MinimumFreeAvatars);
        }

        [Fact]
        public void GetAll_Always_HasAvatarsThatNeedALevel()
        {
            Predicate<UnlockableAvatar> isLockedForNewPlayer = avatar => avatar.RequiredLevel > NewPlayerLevel;
            Assert.Contains(_service.GetAll(), isLockedForNewPlayer);
        }

        [Fact]
        public void GetAll_Always_HasDifferentIdentifiers()
        {
            List<int> identifiers = _service.GetAll().Select(avatar => avatar.Id).ToList();

            Assert.Equal(identifiers.Count, identifiers.Distinct().Count());
        }

        [Fact]
        public void GetAll_Always_StartsAtTheDefaultAvatar()
        {
            List<int> identifiers = _service.GetAll().Select(avatar => avatar.Id).ToList();

            Assert.Equal(AvatarService.DefaultAvatarId, identifiers[FirstAvatarPosition]);
        }

        [Fact]
        public void GetAll_Always_HasConsecutiveIdentifiersFromTheDefaultAvatar()
        {
            Func<UnlockableAvatar, int> readId = avatar => avatar.Id;
            List<int> identifiersExpected = Enumerable
                .Range(AvatarService.DefaultAvatarId, _service.GetAll().Count)
                .ToList();

            List<int> identifiersResult = _service.GetAll().Select(readId).ToList();

            Assert.Equal(identifiersExpected, identifiersResult);
        }

        [Fact]
        public void GetAll_Always_NeverNeedsMoreThanTheLastLevelOfTheGame()
        {
            Func<UnlockableAvatar, int> readLevel = avatar => avatar.RequiredLevel;

            int highestRequiredLevel = _service.GetAll().Max(readLevel);

            Assert.True(highestRequiredLevel <= LastLevelOfTheGame);
        }

        [Fact]
        public void GetAll_ChangingTheReturnedList_DoesNotChangeTheCatalog()
        {
            List<UnlockableAvatar> firstCopy = _service.GetAll();
            int countExpected = firstCopy.Count;

            firstCopy.Clear();

            Assert.Equal(countExpected, _service.GetAll().Count);
        }

        private static Player CreatePlayer(int avatarId)
        {
            var player = new Player
            {
                Id = PlayerId,
                Username = PlayerName,
                DisplayName = PlayerName,
                AvatarId = avatarId,
                XP = PlayerExperience
            };
            return player;
        }

        private static LevelTable CreateLevelTable()
        {
            int[] thresholds =
            {
                NoExperience,
                SecondLevelExperience,
                ThirdLevelExperience,
                FourthLevelExperience,
                FifthLevelExperience,
                SixthLevelExperience
            };

            return new LevelTable(thresholds);
        }

        private void AddPlayer()
        {
            _players.Add(CreatePlayer(CurrentAvatarId));
        }
    }
}
