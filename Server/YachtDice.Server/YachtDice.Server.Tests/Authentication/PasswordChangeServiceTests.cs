using System;
using System.Linq;
using Xunit;
using YachtDice.Server.Data;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Logic.Security;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Authentication
{
    /// <summary>
    /// Rules of the password change that a player asks for from the settings while being logged in.
    /// </summary>
    public class PasswordChangeServiceTests
    {
        private const int PlayerId = 7;
        private const char FillCharacter = 'a';
        private const string DisplayName = "emilio";
        private const string UnknownName = "nobody";
        private const string BlankName = "  ";
        private const int OtherPlayerId = 2;
        private const string OtherDisplayName = "gabriel";
        private const string OtherPassword = "OtherPass321!";
        private const string OldPassword = "OldPass123!";
        private const string NewPassword = "NewPass456!";
        private const string WrongPassword = "WrongPass789!";
        private const string WeakPassword = "abc";
        private const string Digit = "1";

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly InMemoryPasswordResetRepository _passwords;
        private readonly PasswordService _service;

        /// <summary>
        /// Prepares the service with one registered player.
        /// </summary>
        public PasswordChangeServiceTests()
        {
            _players.Add(new Player
            {
                Id = PlayerId,
                DisplayName = DisplayName,
                PwdHash = PasswordHasher.ComputeHash(OldPassword)
            });
            _passwords = new InMemoryPasswordResetRepository(_players);
            _service = new PasswordService(
                _passwords,
                InMemoryEmailSenders.CreatePasswordReset(new InMemoryEmailService()),
                new LoginAttemptTracker(_players));
        }

        [Fact]
        public void ChangePassword_RightCurrentPassword_ReturnsSuccess()
        {
            PasswordChangeStatus statusResult = _service.ChangePassword(DisplayName, OldPassword, NewPassword);

            Assert.Equal(PasswordChangeStatus.Success, statusResult);
        }

        [Fact]
        public void ChangePassword_RightCurrentPassword_SavesTheNewPassword()
        {
            _service.ChangePassword(DisplayName, OldPassword, NewPassword);

            Assert.True(PasswordHasher.Verify(NewPassword, _players.Players.Single().PwdHash));
        }

        [Fact]
        public void ChangePassword_WrongCurrentPassword_ReturnsWrongCurrentPassword()
        {
            PasswordChangeStatus statusResult = _service.ChangePassword(
                DisplayName,
                WrongPassword, NewPassword);

            Assert.Equal(PasswordChangeStatus.WrongCurrentPassword, statusResult);
        }

        [Fact]
        public void ChangePassword_WrongCurrentPassword_KeepsTheOldPassword()
        {
            _service.ChangePassword(DisplayName, WrongPassword, NewPassword);

            Assert.True(PasswordHasher.Verify(OldPassword, _players.Players.Single().PwdHash));
        }

        [Fact]
        public void ChangePassword_EmptyCurrentPassword_ReturnsWrongCurrentPassword()
        {
            PasswordChangeStatus statusResult = _service.ChangePassword(
                DisplayName,
                string.Empty, NewPassword);

            Assert.Equal(PasswordChangeStatus.WrongCurrentPassword, statusResult);
        }

        [Fact]
        public void ChangePassword_CurrentPasswordLongerThanTheMaximum_ReturnsWrongCurrentPassword()
        {
            var tooLong = new string(FillCharacter, CredentialRules.PasswordMaxLength + 1);

            PasswordChangeStatus statusResult = _service.ChangePassword(DisplayName, tooLong, NewPassword);

            Assert.Equal(PasswordChangeStatus.WrongCurrentPassword, statusResult);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("12345678")]
        [InlineData("abcdefgh")]
        public void ChangePassword_WeakNewPassword_ReturnsInvalidNewPassword(string weakPassword)
        {
            PasswordChangeStatus statusResult = _service.ChangePassword(
                DisplayName,
                OldPassword, weakPassword);

            Assert.Equal(PasswordChangeStatus.InvalidNewPassword, statusResult);
        }

        [Fact]
        public void ChangePassword_NewPasswordLongerThanTheMaximum_ReturnsInvalidNewPassword()
        {
            var tooLong = new string(FillCharacter, CredentialRules.PasswordMaxLength) + Digit;

            PasswordChangeStatus statusResult = _service.ChangePassword(DisplayName, OldPassword, tooLong);

            Assert.Equal(PasswordChangeStatus.InvalidNewPassword, statusResult);
        }

        [Fact]
        public void ChangePassword_WeakNewPassword_KeepsTheOldPassword()
        {
            _service.ChangePassword(DisplayName, OldPassword, WeakPassword);

            Assert.True(PasswordHasher.Verify(OldPassword, _players.Players.Single().PwdHash));
        }

        [Fact]
        public void ChangePassword_NewPasswordEqualToTheCurrentOne_ReturnsPasswordUsedBefore()
        {
            PasswordChangeStatus statusResult = _service.ChangePassword(
                DisplayName,
                OldPassword, OldPassword);

            Assert.Equal(PasswordChangeStatus.PasswordUsedBefore, statusResult);
        }

        [Fact]
        public void ChangePassword_ReturningToThePreviousPassword_ReturnsPasswordUsedBefore()
        {
            _service.ChangePassword(DisplayName, OldPassword, NewPassword);

            PasswordChangeStatus statusResult = _service.ChangePassword(
                DisplayName,
                NewPassword, OldPassword);

            Assert.Equal(PasswordChangeStatus.PasswordUsedBefore, statusResult);
        }

        [Fact]
        public void ChangePassword_PreviousPasswordOfAnotherPlayer_ReturnsSuccess()
        {
            _players.Add(new Player
            {
                Id = OtherPlayerId,
                DisplayName = OtherDisplayName,
                PwdHash = PasswordHasher.ComputeHash(OtherPassword)
            });
            _service.ChangePassword(DisplayName, OldPassword, NewPassword);

            PasswordChangeStatus statusResult = _service.ChangePassword(OtherDisplayName, OtherPassword, OldPassword);

            Assert.Equal(PasswordChangeStatus.Success, statusResult);
        }

        [Fact]
        public void GetSecuritySummary_AnotherPlayerChangedThePassword_SaysNothingHappened()
        {
            _players.Add(new Player
            {
                Id = OtherPlayerId,
                DisplayName = OtherDisplayName,
                PwdHash = PasswordHasher.ComputeHash(OtherPassword)
            });
            _service.ChangePassword(OtherDisplayName, OtherPassword, NewPassword);

            SecuritySummary summary = _service.GetSecuritySummary(DisplayName);

            Assert.False(summary.HasPasswordChange);
        }

        [Fact]
        public void ChangePassword_UnknownPlayer_ReturnsPlayerNotFound()
        {
            PasswordChangeStatus statusResult = _service.ChangePassword(
                UnknownName,
                OldPassword, NewPassword);

            Assert.Equal(PasswordChangeStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void ChangePassword_BlankName_ReturnsPlayerNotFound()
        {
            PasswordChangeStatus statusResult = _service.ChangePassword(BlankName, OldPassword, NewPassword);

            Assert.Equal(PasswordChangeStatus.PlayerNotFound, statusResult);
        }

        [Fact]
        public void ChangePassword_TooManyWrongCurrentPasswords_LocksTheAccount()
        {
            RegisterWrongPasswords(LoginAttemptTracker.FailuresForTemporaryLock);

            PasswordChangeStatus statusResult = _service.ChangePassword(
                DisplayName,
                OldPassword, NewPassword);

            Assert.Equal(PasswordChangeStatus.TooManyAttempts, statusResult);
        }

        [Fact]
        public void ChangePassword_LockedAccount_KeepsTheOldPassword()
        {
            RegisterWrongPasswords(LoginAttemptTracker.FailuresForTemporaryLock);

            _service.ChangePassword(DisplayName, OldPassword, NewPassword);

            Assert.True(PasswordHasher.Verify(OldPassword, _players.Players.Single().PwdHash));
        }

        [Fact]
        public void GetSecuritySummary_PlayerWhoNeverChangedThePassword_SaysNothingHappened()
        {
            var summaryExpected = new { HasPasswordChange = false, HasRecentLock = false };

            SecuritySummary summaryResult = _service.GetSecuritySummary(DisplayName);

            Assert.Equivalent(summaryExpected, summaryResult);
        }

        [Fact]
        public void GetSecuritySummary_RecentLock_ShowsTheLockAndItsReason()
        {
            DateTime lockedUntil = DateTime.UtcNow.AddHours(1);
            _players.SaveLock(PlayerId, LoginLock.Daily.ToString(), lockedUntil);
            var summaryExpected = new
            {
                HasRecentLock = true,
                LockedUntil = lockedUntil,
                LockReason = LoginLock.Daily.ToString()
            };

            SecuritySummary summaryResult = _service.GetSecuritySummary(DisplayName);

            Assert.Equivalent(summaryExpected, summaryResult);
        }

        [Fact]
        public void Constructor_NullEmailSender_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new PasswordService(_passwords, null, new LoginAttemptTracker(_players)));
        }

        [Fact]
        public void Constructor_NullPasswordRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new PasswordService(
                    null,
                    InMemoryEmailSenders.CreatePasswordReset(new InMemoryEmailService()),
                    new LoginAttemptTracker(_players)));
        }

        private void RegisterWrongPasswords(int count)
        {
            for (int attempt = 0; attempt < count; attempt++)
            {
                _service.ChangePassword(DisplayName, WrongPassword, NewPassword);
            }
        }
    }
}
