using System;
using Xunit;
using YachtDice.Server.Logic.Security;
using YachtDice.Server.Services.Common;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Common
{
    /// <summary>
    /// Parts that every service shares to know who calls.
    /// </summary>
    public class SessionAccessTests
    {
        [Fact]
        public void Constructor_NullSessions_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new SessionAccess(null, new InMemoryPlayerIdFinder()));
        }

        [Fact]
        public void Constructor_NullPlayerIds_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new SessionAccess(new SessionRegistry(), null));
        }

        [Fact]
        public void Constructor_NullAccessInAService_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new InMemoryService(null));
        }
    }
}
