using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Security.Cryptography;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Passkeys
{
    /// <summary>
    /// Keeps in memory the challenges that were issued and are waiting for an answer. A challenge can be used
    /// only once and only before it expires, so an answer that someone copies cannot be played again.
    /// </summary>
    public sealed class PasskeyChallengeStore
    {
        private readonly ConcurrentDictionary<string, PendingChallenge> _pendingChallenges =
            new ConcurrentDictionary<string, PendingChallenge>();

        private readonly Func<DateTime> _clock;

        /// <summary>
        /// Initializes a store that uses the clock of the computer.
        /// </summary>
        public PasskeyChallengeStore()
            : this(() => DateTime.UtcNow)
        {
        }

        /// <summary>
        /// Initializes a store with the clock that decides when a challenge expires.
        /// </summary>
        /// <param name="clock">Function that gives the current moment in UTC.</param>
        /// <exception cref="ArgumentNullException">The clock is null.</exception>
        public PasskeyChallengeStore(Func<DateTime> clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock), LogMessages.NullClockMessage);
        }

        /// <summary>
        /// Issues a new challenge, unless too many challenges are waiting.
        /// </summary>
        /// <param name="purpose">What the challenge is for.</param>
        /// <param name="playerId">Player that asked for it; zero for a login.</param>
        /// <param name="pendingChallenge">The challenge; only valid when the method returns true.</param>
        /// <returns>True if the challenge was issued.</returns>
        public bool TryIssue(PasskeyPurpose purpose, int playerId, out PendingChallenge pendingChallenge)
        {
            pendingChallenge = null;

            RemoveExpired();

            bool canIssue = _pendingChallenges.Count < PasskeyRules.MaxPendingChallenges;

            if (canIssue)
            {
                pendingChallenge = new PendingChallenge(
                    Base64Url.Encode(CreateRandom()),
                    CreateRandom(),
                    _clock().AddMinutes(PasskeyRules.ChallengeMinutes))
                {
                    Purpose = purpose,
                    PlayerId = playerId
                };
                _pendingChallenges[pendingChallenge.Id] = pendingChallenge;
            }

            return canIssue;
        }

        /// <summary>
        /// Takes a challenge out of the store. It is removed even if it is not valid, so it cannot be tried twice.
        /// </summary>
        /// <param name="challengeId">Identifier that the client sent.</param>
        /// <param name="purpose">Purpose that the challenge must have.</param>
        /// <param name="pendingChallenge">The challenge; null if it was not found, expired or has another use.</param>
        /// <returns>True if the challenge can be used.</returns>
        public bool TryTake(string challengeId, PasskeyPurpose purpose, out PendingChallenge pendingChallenge)
        {
            var isUsable = false;

            pendingChallenge = null;

            if (!string.IsNullOrEmpty(challengeId)
                && _pendingChallenges.TryRemove(challengeId, out PendingChallenge takenChallenge))
            {
                isUsable = takenChallenge.Purpose == purpose && takenChallenge.ExpiresAt > _clock();

                if (isUsable)
                {
                    pendingChallenge = takenChallenge;
                }
            }

            return isUsable;
        }

        private void RemoveExpired()
        {
            DateTime now = _clock();
            Func<PendingChallenge, bool> hasExpired = pendingChallenge => pendingChallenge.ExpiresAt <= now;
            string[] expiredIds = _pendingChallenges.Values
                .Where(hasExpired)
                .Select(pendingChallenge => pendingChallenge.Id)
                .ToArray();

            foreach (string expiredId in expiredIds)
            {
                _pendingChallenges.TryRemove(expiredId, out PendingChallenge removedChallenge);
            }
        }

        private static byte[] CreateRandom()
        {
            var randomBytes = new byte[PasskeyRules.ChallengeSize];

            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(randomBytes);
            }

            return randomBytes;
        }
    }
}
