using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using YachtDice.Server.Data;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Authentication
{
    /// <summary>
    /// Locks of an account after wrong passwords: five minutes after three in a row, a day after ten in a day.
    /// </summary>
    public class LoginAttemptTrackerTests
    {
        private const int PlayerId = 7;
        private const int OtherPlayerId = 8;
        private const int FourMinutes = 4;
        private const int SixMinutes = 6;
        private const int TenMinutes = 10;
        private const int TwentyFiveHours = 25;

        private static readonly DateTime _start = DateTime.UtcNow;

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly LoginAttemptTracker _tracker;

        /// <summary>
        /// Prepares a tracker whose locks are saved in memory.
        /// </summary>
        public LoginAttemptTrackerTests()
        {
            _tracker = new LoginAttemptTracker(_players);
        }

        [Fact]
        public void RegisterFailure_TwoWrongPasswords_DoesNotLock()
        {
            _tracker.RegisterFailure(PlayerId, _start);

            LoginLock newLockResult = _tracker.RegisterFailure(PlayerId, _start);

            Assert.Equal(LoginLock.None, newLockResult);
        }

        [Fact]
        public void RegisterFailure_ThirdWrongPasswordInARow_LocksTemporarily()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForTemporaryLock - 1, _start);

            LoginLock newLockResult = _tracker.RegisterFailure(PlayerId, _start);

            Assert.Equal(LoginLock.Temporary, newLockResult);
        }

        [Fact]
        public void GetLock_FourMinutesAfterATemporaryLock_IsStillLocked()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForTemporaryLock, _start);

            LoginLock currentLockResult = _tracker.GetLock(PlayerId, _start.AddMinutes(FourMinutes));

            Assert.Equal(LoginLock.Temporary, currentLockResult);
        }

        [Fact]
        public void GetLock_SixMinutesAfterATemporaryLock_IsUnlocked()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForTemporaryLock, _start);

            LoginLock currentLockResult = _tracker.GetLock(PlayerId, _start.AddMinutes(SixMinutes));

            Assert.Equal(LoginLock.None, currentLockResult);
        }

        [Fact]
        public void RegisterSuccess_AfterTwoWrongPasswords_StartsTheCountAgain()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForTemporaryLock - 1, _start);
            _tracker.RegisterSuccess(PlayerId);

            LoginLock newLockResult = _tracker.RegisterFailure(PlayerId, _start);

            Assert.Equal(LoginLock.None, newLockResult);
        }

        [Fact]
        public void RegisterFailure_TenthWrongPasswordOfTheDay_LocksForTheDay()
        {
            DateTime moment = _start;

            for (int failureIndex = 1; failureIndex < LoginAttemptTracker.FailuresForDailyLock; failureIndex++)
            {
                _tracker.RegisterFailure(PlayerId, moment);
                _tracker.RegisterSuccess(PlayerId);
                moment = moment.AddMinutes(TenMinutes);
            }

            LoginLock newLockResult = _tracker.RegisterFailure(PlayerId, moment);

            Assert.Equal(LoginLock.Daily, newLockResult);
        }

        [Fact]
        public void GetLock_TwentyFiveHoursAfterADailyLock_IsUnlocked()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForDailyLock, _start);

            LoginLock currentLockResult = _tracker.GetLock(PlayerId, _start.AddHours(TwentyFiveHours));

            Assert.Equal(LoginLock.None, currentLockResult);
        }

        [Fact]
        public void GetLock_AnotherAccount_IsNotLocked()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForTemporaryLock, _start);

            LoginLock currentLockResult = _tracker.GetLock(OtherPlayerId, _start);

            Assert.Equal(LoginLock.None, currentLockResult);
        }

        [Fact]
        public void GetLock_LockSavedBeforeTheServerRestarted_KeepsTheAccountLocked()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForTemporaryLock, _start);
            var restartedTracker = new LoginAttemptTracker(_players);

            LoginLock lockResult = restartedTracker.GetLock(PlayerId, _start.AddMinutes(FourMinutes));

            Assert.Equal(LoginLock.Temporary, lockResult);
        }

        [Fact]
        public void GetLock_SavedLockAlreadyEnded_ReturnsNone()
        {
            _players.SaveLock(PlayerId, LoginLock.Daily.ToString(), _start);

            LoginLock lockResult = _tracker.GetLock(PlayerId, _start.AddMinutes(TenMinutes));

            Assert.Equal(LoginLock.None, lockResult);
        }

        [Fact]
        public void FindLocks_PlayerLockedBefore_ReturnsTheSavedLock()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForTemporaryLock, _start);

            AccountLock lastLock = _tracker.FindLocks(PlayerId).Single();

            Assert.Equal(LoginLock.Temporary.ToString(), lastLock.LockType);
        }

        [Fact]
        public void FindLocks_PlayerNeverLocked_ReturnsAnEmptyList()
        {
            List<AccountLock> locksResult = _tracker.FindLocks(OtherPlayerId);

            Assert.Empty(locksResult);
        }

        [Fact]
        public void Constructor_NullRepository_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new LoginAttemptTracker(null));
        }

        [Fact]
        public void ToStatus_TemporaryLock_ReturnsTemporarilyLocked()
        {
            LoginStatus statusResult = LoginAttemptTracker.ToStatus(LoginLock.Temporary);

            Assert.Equal(LoginStatus.TemporarilyLocked, statusResult);
        }

        [Fact]
        public void ToStatus_DailyLock_ReturnsLockedForTheDay()
        {
            LoginStatus statusResult = LoginAttemptTracker.ToStatus(LoginLock.Daily);

            Assert.Equal(LoginStatus.LockedForTheDay, statusResult);
        }

        [Fact]
        public void ToStatus_LockForReports_ReturnsSuspendedByReports()
        {
            LoginStatus statusResult = LoginAttemptTracker.ToStatus(LoginLock.Reported);

            Assert.Equal(LoginStatus.SuspendedByReports, statusResult);
        }

        [Fact]
        public void RegisterFailure_WrongPasswordDuringATemporaryLock_KeepsTheAccountLocked()
        {
            FailTimes(PlayerId, LoginAttemptTracker.FailuresForTemporaryLock, _start);
            _tracker.RegisterFailure(PlayerId, _start.AddMinutes(FourMinutes));

            LoginLock currentLockResult = _tracker.GetLock(PlayerId, _start.AddMinutes(FourMinutes));

            Assert.Equal(LoginLock.Temporary, currentLockResult);
        }

        [Fact]
        public void RegisterSuccess_AccountWithoutFailures_DoesNotLock()
        {
            _tracker.RegisterSuccess(PlayerId);

            LoginLock currentLockResult = _tracker.GetLock(PlayerId, _start);

            Assert.Equal(LoginLock.None, currentLockResult);
        }

        private void FailTimes(int playerId, int failures, DateTime moment)
        {
            for (int failureIndex = 0; failureIndex < failures; failureIndex++)
            {
                _tracker.RegisterFailure(playerId, moment);
            }
        }
    }
}
