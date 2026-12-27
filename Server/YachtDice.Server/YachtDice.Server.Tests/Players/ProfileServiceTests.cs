using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using YachtDice.Server.Data;
using YachtDice.Server.Logic.Moderation;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Logic.Security;
using YachtDice.Server.Tests.Configuration;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Players
{
    /// <summary>
    /// Rules to change the username of a player: it must be valid, polite and not used by another player.
    /// </summary>
    public class ProfileServiceTests
    {
        private const string CurrentUsername = "emilio";
        private const string OtherUsername = "gabriel";
        private const string NewUsername = "emilio_23";
        private const string SecondNewUsername = "emilio_24";
        private const int TenDays = 10;
        private const int FortyDays = 40;
        private const string UnknownName = "ramiro_lopez";
        private const string BlankName = "  ";
        private const string PaddedNewUsername = "  emilio_23  ";
        private const string InvalidUsername = "emilio 23!";
        private const string OffensiveWord = "badword";
        private const string UpperCaseCurrentUsername = "EMILIO";
        private const string CurrentPassword = "Secret123!";
        private const string WrongPassword = "Wrong123!";
        private const int CurrentPlayerId = 1;
        private const int OtherPlayerId = 2;
        private const int FirstGameAchievementId = 1;
        private const int FirstWinAchievementId = 2;
        private const int CollectorAchievementId = 22;
        private const int UnknownTitleId = 99;
        private const int WinningScore = 95;
        private const string SavedTitleText = "2";
        private const string NoTitleText = "";
        private const string MexicoFlagCode = "mx";
        private const string SpainFlagCodeInUpperCase = "ES";
        private const string SpainFlagCode = "es";
        private const string OneLetterFlagCode = "m";
        private const string ThreeLetterFlagCode = "mex";
        private const string SymbolFlagCode = "1!";
        private const string NoFlagCode = "";
        private const int TwoPlayers = 2;
        private const int NoExperience = 0;

        private static readonly LevelTable _singleLevel = new LevelTable(new[] { NoExperience });

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly InMemoryGameHistoryRepository _history = new InMemoryGameHistoryRepository();
        private readonly AchievementCatalog _catalog = GameRulesFile.Load().Achievements;
        private readonly ProfileService _service;

        /// <summary>
        /// Prepares the service with two registered players.
        /// </summary>
        public ProfileServiceTests()
        {
            _service = new ProfileService(
                _players,
                new OffensiveWordFilter(new[] { OffensiveWord }),
                CreateAchievements());
            _players.Add(CreatePlayer(CurrentPlayerId, CurrentUsername));
            _players.Add(CreatePlayer(OtherPlayerId, OtherUsername));
        }

        [Fact]
        public void Constructor_NullRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ProfileService(
                null,
                new OffensiveWordFilter(new string[0]),
                CreateAchievements()));
        }

        [Fact]
        public void Constructor_NullWordFilter_ThrowsArgumentNullException()
        {
            PlayerAchievements achievements = CreateAchievements();

            Assert.Throws<ArgumentNullException>(() => new ProfileService(_players, null, achievements));
        }

        [Fact]
        public void Constructor_NullAchievements_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ProfileService(_players, new OffensiveWordFilter(new string[0]), null));
        }

        [Fact]
        public void GetAchievements_AnyPlayer_ReturnsEveryAchievement()
        {
            List<AchievementStatus> achievements = _service.GetAchievements(CurrentUsername);

            Assert.Equal(_catalog.Rules.Count, achievements.Count);
        }

        [Fact]
        public void GetAchievements_PlayerWithoutGames_HasNoUnlockedAchievements()
        {
            List<int> unlockedIds = FindUnlockedIds();

            Assert.Empty(unlockedIds);
        }

        [Fact]
        public void GetAchievements_PlayerWhoWonOneGame_UnlocksTheFirstGameAndTheFirstWin()
        {
            _history.AddPlayedGame(CurrentPlayerId, WinningScore, true);
            var idsExpected = new List<int> { FirstGameAchievementId, FirstWinAchievementId };

            List<int> unlockedIdsResult = FindUnlockedIds();

            Assert.Equal(idsExpected, unlockedIdsResult);
        }

        [Fact]
        public void ChangeTitle_DefaultTitle_ReturnsSuccess()
        {
            TitleChangeStatus statusResult = _service.ChangeTitle(CurrentUsername, AchievementCatalog.DefaultTitleId);

            Assert.Equal(TitleChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeTitle_UnlockedTitle_ReturnsSuccess()
        {
            _history.AddPlayedGame(CurrentPlayerId, WinningScore, true);

            TitleChangeStatus statusResult = _service.ChangeTitle(CurrentUsername, FirstWinAchievementId);

            Assert.Equal(TitleChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeTitle_UnlockedTitle_SavesTheTitle()
        {
            _history.AddPlayedGame(CurrentPlayerId, WinningScore, true);

            _service.ChangeTitle(CurrentUsername, FirstWinAchievementId);

            Assert.Equal(SavedTitleText, _players.FindTitle(CurrentPlayerId));
        }

        [Fact]
        public void ChangeTitle_LockedTitle_ReturnsTitleLocked()
        {
            TitleChangeStatus statusResult = _service.ChangeTitle(CurrentUsername, FirstWinAchievementId);

            Assert.Equal(TitleChangeStatus.TitleLocked, statusResult);
        }

        [Fact]
        public void ChangeTitle_LockedTitle_DoesNotSaveAnything()
        {
            _service.ChangeTitle(CurrentUsername, FirstWinAchievementId);

            Assert.Equal(NoTitleText, _players.FindTitle(CurrentPlayerId));
        }

        [Fact]
        public void ChangeTitle_UnknownTitle_ReturnsTitleNotFound()
        {
            TitleChangeStatus statusResult = _service.ChangeTitle(CurrentUsername, UnknownTitleId);

            Assert.Equal(TitleChangeStatus.TitleNotFound, statusResult);
        }

        [Fact]
        public void ChangeTitle_AchievementWithoutTitle_ReturnsTitleNotFound()
        {
            TitleChangeStatus statusResult = _service.ChangeTitle(CurrentUsername, CollectorAchievementId);

            Assert.Equal(TitleChangeStatus.TitleNotFound, statusResult);
        }

        [Fact]
        public void ChangeTitle_UnknownPlayer_ReturnsPlayerNotFound()
        {
            TitleChangeStatus statusResult = _service.ChangeTitle(UnknownName, AchievementCatalog.DefaultTitleId);

            Assert.Equal(TitleChangeStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void ChangeFlag_ValidCode_ReturnsSuccess()
        {
            FlagChangeStatus statusResult = _service.ChangeFlag(CurrentUsername, MexicoFlagCode);

            Assert.Equal(FlagChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeFlag_ValidCode_SavesTheCode()
        {
            _service.ChangeFlag(CurrentUsername, MexicoFlagCode);

            Assert.Equal(MexicoFlagCode, _players.FindFlagCode(CurrentPlayerId));
        }

        [Fact]
        public void ChangeFlag_CodeInUpperCase_SavesItInLowerCase()
        {
            _service.ChangeFlag(CurrentUsername, SpainFlagCodeInUpperCase);

            Assert.Equal(SpainFlagCode, _players.FindFlagCode(CurrentPlayerId));
        }

        [Fact]
        public void ChangeFlag_EmptyCode_RemovesTheFlag()
        {
            _service.ChangeFlag(CurrentUsername, MexicoFlagCode);

            _service.ChangeFlag(CurrentUsername, NoFlagCode);

            Assert.Equal(NoFlagCode, _players.FindFlagCode(CurrentPlayerId));
        }

        [Fact]
        public void ChangeFlag_NullCode_ReturnsSuccess()
        {
            FlagChangeStatus statusResult = _service.ChangeFlag(CurrentUsername, null);

            Assert.Equal(FlagChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeFlag_OneLetter_ReturnsInvalidFlag()
        {
            FlagChangeStatus statusResult = _service.ChangeFlag(CurrentUsername, OneLetterFlagCode);

            Assert.Equal(FlagChangeStatus.InvalidFlag, statusResult);
        }

        [Fact]
        public void ChangeFlag_ThreeLetters_ReturnsInvalidFlag()
        {
            FlagChangeStatus statusResult = _service.ChangeFlag(CurrentUsername, ThreeLetterFlagCode);

            Assert.Equal(FlagChangeStatus.InvalidFlag, statusResult);
        }

        [Fact]
        public void ChangeFlag_DigitAndSymbol_ReturnsInvalidFlag()
        {
            FlagChangeStatus statusResult = _service.ChangeFlag(CurrentUsername, SymbolFlagCode);

            Assert.Equal(FlagChangeStatus.InvalidFlag, statusResult);
        }

        [Fact]
        public void ChangeFlag_InvalidCode_DoesNotSaveAnything()
        {
            _service.ChangeFlag(CurrentUsername, ThreeLetterFlagCode);

            Assert.Equal(NoFlagCode, _players.FindFlagCode(CurrentPlayerId));
        }

        [Fact]
        public void ChangeFlag_UnknownPlayer_ReturnsPlayerNotFound()
        {
            FlagChangeStatus statusResult = _service.ChangeFlag(UnknownName, MexicoFlagCode);

            Assert.Equal(FlagChangeStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void ChangeUsername_ChangedTenDaysAgo_ReturnsChangedRecently()
        {
            _players.FindByName(CurrentUsername).Single().LastUserChange = DateTime.UtcNow.AddDays(-TenDays);

            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, NewUsername);

            Assert.Equal(UsernameChangeStatus.ChangedRecently, statusResult);
        }

        [Fact]
        public void ChangeUsername_ChangedFortyDaysAgo_ReturnsSuccess()
        {
            _players.FindByName(CurrentUsername).Single().LastUserChange = DateTime.UtcNow.AddDays(-FortyDays);

            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, NewUsername);

            Assert.Equal(UsernameChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeUsername_SameUsernameAfterARecentChange_ReturnsSuccess()
        {
            _players.FindByName(CurrentUsername).Single().LastUserChange = DateTime.UtcNow.AddDays(-TenDays);

            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, CurrentUsername);

            Assert.Equal(UsernameChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeUsername_SecondChangeRightAway_ReturnsChangedRecently()
        {
            _service.ChangeUsername(CurrentUsername, NewUsername);

            UsernameChangeStatus statusResult = _service.ChangeUsername(NewUsername, SecondNewUsername);

            Assert.Equal(UsernameChangeStatus.ChangedRecently, statusResult);
        }

        [Fact]
        public void ChangeUsername_FreeValidName_ReturnsSuccess()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, NewUsername);

            Assert.Equal(UsernameChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeUsername_FreeValidName_SavesTheNewUsername()
        {
            _service.ChangeUsername(CurrentUsername, NewUsername);

            Assert.Equal(NewUsername, _players.Players[0].Username);
        }

        [Fact]
        public void ChangeUsername_FreeValidName_UpdatesTheDisplayName()
        {
            _service.ChangeUsername(CurrentUsername, NewUsername);

            Assert.Equal(NewUsername, _players.Players[0].DisplayName);
        }

        [Fact]
        public void ChangeUsername_NameWithSpaces_SavesItWithoutThem()
        {
            _service.ChangeUsername(CurrentUsername, PaddedNewUsername);

            Assert.Equal(NewUsername, _players.Players[0].Username);
        }

        [Fact]
        public void ChangeUsername_UnknownPlayer_ReturnsPlayerNotFound()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(UnknownName, NewUsername);

            Assert.Equal(UsernameChangeStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void ChangeUsername_BlankCurrentName_ReturnsPlayerNotFound()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(BlankName, NewUsername);

            Assert.Equal(UsernameChangeStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void ChangeUsername_InvalidCharacters_ReturnsInvalidUsername()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, InvalidUsername);

            Assert.Equal(UsernameChangeStatus.InvalidUsername, statusResult);
        }

        [Fact]
        public void ChangeUsername_NullNewUsername_ReturnsInvalidUsername()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, null);

            Assert.Equal(UsernameChangeStatus.InvalidUsername, statusResult);
        }

        [Fact]
        public void ChangeUsername_OffensiveWord_ReturnsOffensiveUsername()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, OffensiveWord);

            Assert.Equal(UsernameChangeStatus.OffensiveUsername, statusResult);
        }

        [Fact]
        public void ChangeUsername_UsedByAnotherPlayer_ReturnsUsernameAlreadyTaken()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, OtherUsername);

            Assert.Equal(UsernameChangeStatus.UsernameAlreadyTaken, statusResult);
        }

        [Fact]
        public void ChangeUsername_UsedByAnotherPlayer_KeepsTheCurrentUsername()
        {
            _service.ChangeUsername(CurrentUsername, OtherUsername);

            Assert.Equal(CurrentUsername, _players.Players[0].Username);
        }

        [Fact]
        public void ChangeUsername_SameNameWithOtherCase_ReturnsSuccess()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, UpperCaseCurrentUsername);

            Assert.Equal(UsernameChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangeUsername_SameName_ReturnsSuccess()
        {
            UsernameChangeStatus statusResult = _service.ChangeUsername(CurrentUsername, CurrentUsername);

            Assert.Equal(UsernameChangeStatus.Success, statusResult);
        }

        [Fact]
        public void DeleteAccount_ExistingPlayer_ReturnsSuccess()
        {
            AccountDeletionStatus statusResult = _service.DeleteAccount(CurrentUsername, CurrentPassword);

            Assert.Equal(AccountDeletionStatus.Success, statusResult);
        }

        [Fact]
        public void DeleteAccount_ExistingPlayer_RemovesThePlayer()
        {
            _service.DeleteAccount(CurrentUsername, CurrentPassword);

            Assert.Empty(_players.FindByUsername(CurrentUsername));
        }

        [Fact]
        public void DeleteAccount_ExistingPlayer_KeepsTheOtherPlayers()
        {
            _service.DeleteAccount(CurrentUsername, CurrentPassword);

            Assert.Single(_players.FindByUsername(OtherUsername));
        }

        [Fact]
        public void DeleteAccount_UsernameInUpperCase_RemovesThePlayer()
        {
            _service.DeleteAccount(UpperCaseCurrentUsername, CurrentPassword);

            Assert.Empty(_players.FindByUsername(CurrentUsername));
        }

        [Fact]
        public void DeleteAccount_UnknownPlayer_ReturnsPlayerNotFound()
        {
            AccountDeletionStatus statusResult = _service.DeleteAccount(UnknownName, CurrentPassword);

            Assert.Equal(AccountDeletionStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void DeleteAccount_UnknownPlayer_KeepsEveryPlayer()
        {
            _service.DeleteAccount(UnknownName, CurrentPassword);

            Assert.Equal(TwoPlayers, _players.Players.Count);
        }

        [Fact]
        public void DeleteAccount_BlankName_ReturnsPlayerNotFound()
        {
            AccountDeletionStatus statusResult = _service.DeleteAccount(BlankName, CurrentPassword);

            Assert.Equal(AccountDeletionStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void DeleteAccount_WrongPassword_ReturnsWrongPassword()
        {
            AccountDeletionStatus statusResult = _service.DeleteAccount(CurrentUsername, WrongPassword);

            Assert.Equal(AccountDeletionStatus.WrongPassword, statusResult);
        }

        [Fact]
        public void DeleteAccount_WrongPassword_KeepsThePlayer()
        {
            _service.DeleteAccount(CurrentUsername, WrongPassword);

            Assert.Equal(TwoPlayers, _players.Players.Count);
        }

        [Fact]
        public void DeleteAccount_CalledTwice_ReturnsPlayerNotFoundTheSecondTime()
        {
            _service.DeleteAccount(CurrentUsername, CurrentPassword);

            AccountDeletionStatus statusResult = _service.DeleteAccount(CurrentUsername, CurrentPassword);

            Assert.Equal(AccountDeletionStatus.PlayerNotFound, statusResult);
        }

        private List<int> FindUnlockedIds()
        {
            Func<AchievementStatus, bool> isUnlocked = achievement => achievement.IsUnlocked;
            Func<AchievementStatus, int> readId = achievement => achievement.Id;

            return _service.GetAchievements(CurrentUsername).Where(isUnlocked).Select(readId).ToList();
        }

        private static Player CreatePlayer(int id, string username)
        {
            var player = new Player
            {
                Id = id,
                Username = username,
                DisplayName = username,
                PwdHash = PasswordHasher.ComputeHash(CurrentPassword)
            };

            return player;
        }

        private PlayerAchievements CreateAchievements()
        {
            return new PlayerAchievements(new PlayerStatisticsService(_players, _history, _singleLevel), _catalog);
        }
    }
}
