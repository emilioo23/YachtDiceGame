using System;
using Xunit;
using YachtDice.Server.Logic.Passkeys;

namespace YachtDice.Server.Tests.Passkeys
{
    /// <summary>
    /// Rules of the store of the challenges that wait for an answer.
    /// </summary>
    public class PasskeyChallengeStoreTests
    {
        private const string UnknownId = "unknown";
        private const int PlayerId = 1;
        private const int MinutesAfterExpiration = 1;

        private static readonly DateTime _start = new DateTime(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc);

        private DateTime _now = _start;
        private readonly PasskeyChallengeStore _store;

        /// <summary>
        /// Prepares a store whose clock the tests can move.
        /// </summary>
        public PasskeyChallengeStoreTests()
        {
            _store = new PasskeyChallengeStore(() => _now);
        }

        [Fact]
        public void TryTake_IssuedChallenge_ReturnsTrue()
        {
            _store.TryIssue(PasskeyPurpose.Login, 0, out PendingChallenge issued);

            bool isUsable = _store.TryTake(issued.Id, PasskeyPurpose.Login, out PendingChallenge pending);

            Assert.True(isUsable);
        }

        [Fact]
        public void TryTake_ChallengeTakenBefore_ReturnsFalse()
        {
            _store.TryIssue(PasskeyPurpose.Login, 0, out PendingChallenge issued);

            _store.TryTake(issued.Id, PasskeyPurpose.Login, out PendingChallenge firstTime);
            bool isUsable = _store.TryTake(issued.Id, PasskeyPurpose.Login, out PendingChallenge secondTime);

            Assert.False(isUsable);
        }

        [Fact]
        public void TryTake_ExpiredChallenge_ReturnsFalse()
        {
            _store.TryIssue(PasskeyPurpose.Login, 0, out PendingChallenge issued);

            _now = issued.ExpiresAt.AddMinutes(MinutesAfterExpiration);
            bool isUsable = _store.TryTake(issued.Id, PasskeyPurpose.Login, out PendingChallenge pending);

            Assert.False(isUsable);
        }

        [Fact]
        public void TryTake_ChallengeOfAnotherPurpose_ReturnsFalse()
        {
            _store.TryIssue(PasskeyPurpose.Registration, PlayerId, out PendingChallenge issued);

            bool isUsable = _store.TryTake(issued.Id, PasskeyPurpose.Login, out PendingChallenge pending);

            Assert.False(isUsable);
        }

        [Fact]
        public void TryTake_UnknownIdentifier_ReturnsFalse()
        {
            bool isUsable = _store.TryTake(UnknownId, PasskeyPurpose.Login, out PendingChallenge pending);

            Assert.False(isUsable);
        }

        [Fact]
        public void Issue_TooManyChallengesWaiting_ReturnsNull()
        {
            for (int challengeIndex = 0; challengeIndex < PasskeyRules.MaxPendingChallenges; challengeIndex++)
            {
                _store.TryIssue(PasskeyPurpose.Login, 0, out _);
            }

            bool isIssued = _store.TryIssue(PasskeyPurpose.Login, 0, out _);

            Assert.False(isIssued);
        }

        [Fact]
        public void Constructor_NullClock_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new PasskeyChallengeStore(null));
        }
    }
}
