using System;
using System.Collections.Generic;
using Xunit;
using YachtDice.Utils;

namespace YachtDice.Client.Tests.Utils
{
    /// <summary>
    /// Secure random numbers used by the confetti of the Yacht celebration.
    /// </summary>
    public class SecureRandomTests
    {
        private const int Repetitions = 300;
        private const int Maximum = 3;
        private const int FirstValue = 0;
        private const int LastValue = Maximum - 1;
        private const int SingleValueMaximum = 1;
        private const int InvalidMaximum = 0;
        private const int SingleDistinctValue = 1;
        private const double UnitMinimum = 0;
        private const double UnitMaximum = 1;

        [Fact]
        public void Next_MaximumOfThree_StaysInsideTheRange()
        {
            var random = new SecureRandom();

            int randomNumber = random.Next(Maximum);

            Assert.InRange(randomNumber, FirstValue, LastValue);
        }

        [Fact]
        public void Next_ManyDraws_ProducesEveryValueOfTheRange()
        {
            var random = new SecureRandom();
            var distinctNumbers = new HashSet<int>();

            for (int repetition = 0; repetition < Repetitions; repetition++)
            {
                distinctNumbers.Add(random.Next(Maximum));
            }

            Assert.Equal(Maximum, distinctNumbers.Count);
        }

        [Fact]
        public void Next_MaximumOfOne_ReturnsZero()
        {
            var random = new SecureRandom();

            int randomValueResult = random.Next(SingleValueMaximum);

            Assert.Equal(FirstValue, randomValueResult);
        }

        [Fact]
        public void Next_MaximumNotGreaterThanZero_ThrowsArgumentOutOfRangeException()
        {
            var random = new SecureRandom();

            Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(InvalidMaximum));
        }

        [Fact]
        public void NextDouble_AnyDraw_StaysInsideTheUnitRange()
        {
            var random = new SecureRandom();

            double drawnValue = random.NextDouble();

            Assert.InRange(drawnValue, UnitMinimum, UnitMaximum);
        }

        [Fact]
        public void NextDouble_ManyDraws_ProducesDifferentValues()
        {
            var random = new SecureRandom();
            var distinctNumbers = new HashSet<double>();

            for (int repetition = 0; repetition < Repetitions; repetition++)
            {
                distinctNumbers.Add(random.NextDouble());
            }

            Assert.NotEqual(SingleDistinctValue, distinctNumbers.Count);
        }
    }
}
