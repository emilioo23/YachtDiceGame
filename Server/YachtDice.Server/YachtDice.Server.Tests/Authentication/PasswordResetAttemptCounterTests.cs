using Xunit;
using YachtDice.Server.Logic.Authentication;

namespace YachtDice.Server.Tests.Authentication
{
    /// <summary>
    /// Count of the wrong recovery codes of each player.
    /// </summary>
    public class PasswordResetAttemptCounterTests
    {
        private const int FirstPlayerId = 1;
        private const int SecondPlayerId = 2;
        private const int OneFailure = 1;
        private const int TwoFailures = 2;
        private const int ThreeFailures = 3;
        private const int NoPlayerId = 0;

        private readonly PasswordResetAttemptCounter _counter = new PasswordResetAttemptCounter();

        [Fact]
        public void RegisterFailure_RepeatedFailures_CountsThemInOrder()
        {
            var failuresExpected = new { First = OneFailure, Second = TwoFailures };

            int firstCount = _counter.RegisterFailure(FirstPlayerId);
            int secondCount = _counter.RegisterFailure(FirstPlayerId);

            var failuresResult = new { First = firstCount, Second = secondCount };
            Assert.Equal(failuresExpected, failuresResult);
        }

        [Fact]
        public void RegisterFailure_TwoPlayers_CountsEachOneApart()
        {
            _counter.RegisterFailure(FirstPlayerId);

            int secondPlayerFailuresResult = _counter.RegisterFailure(SecondPlayerId);

            Assert.Equal(OneFailure, secondPlayerFailuresResult);
        }

        [Fact]
        public void Reset_PlayerWithFailures_CountsTheNextFailureAsTheFirst()
        {
            _counter.RegisterFailure(FirstPlayerId);
            _counter.Reset(FirstPlayerId);

            int failuresResult = _counter.RegisterFailure(FirstPlayerId);

            Assert.Equal(OneFailure, failuresResult);
        }

        [Fact]
        public void RegisterFailure_ThreeFailures_ReturnsThree()
        {
            _counter.RegisterFailure(FirstPlayerId);
            _counter.RegisterFailure(FirstPlayerId);

            int failuresResult = _counter.RegisterFailure(FirstPlayerId);

            Assert.Equal(ThreeFailures, failuresResult);
        }

        [Fact]
        public void Reset_PlayerWithoutFailures_CountsTheNextFailureAsTheFirst()
        {
            _counter.Reset(FirstPlayerId);

            int failuresResult = _counter.RegisterFailure(FirstPlayerId);

            Assert.Equal(OneFailure, failuresResult);
        }

        [Fact]
        public void Reset_OnePlayer_KeepsTheFailuresOfTheOtherPlayer()
        {
            _counter.RegisterFailure(FirstPlayerId);
            _counter.RegisterFailure(SecondPlayerId);
            _counter.Reset(FirstPlayerId);

            int failuresResult = _counter.RegisterFailure(SecondPlayerId);

            Assert.Equal(TwoFailures, failuresResult);
        }

        [Fact]
        public void Reset_CalledTwice_CountsTheNextFailureAsTheFirst()
        {
            _counter.RegisterFailure(FirstPlayerId);
            _counter.Reset(FirstPlayerId);
            _counter.Reset(FirstPlayerId);

            int failuresResult = _counter.RegisterFailure(FirstPlayerId);

            Assert.Equal(OneFailure, failuresResult);
        }

        [Fact]
        public void RegisterFailure_PlayerWithZeroIdentifier_CountsTheFailure()
        {
            int failuresResult = _counter.RegisterFailure(NoPlayerId);

            Assert.Equal(OneFailure, failuresResult);
        }
    }
}
