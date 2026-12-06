using Xunit;
using YachtDice.Client.Logic.Dice;

namespace YachtDice.Client.Tests.Dice
{
    /// <summary>
    /// The turn that leaves a face of a die looking up: a vector turned around an axis by some degrees.
    /// </summary>
    public class FaceUpRotationTests
    {
        private const double QuarterTurn = 90;
        private const double HalfTurn = 180;
        private const double FullTurn = 360;
        private const double NoTurn = 0;
        private const int RoundingDecimals = 6;
        private const double One = 1;
        private const double Zero = 0;
        private const double FirstValue = 0.3;
        private const double SecondValue = -0.7;
        private const double ThirdValue = 0.2;

        private static readonly DiceVector _axisX = new DiceVector(One, Zero, Zero);
        private static readonly DiceVector _axisY = new DiceVector(Zero, One, Zero);
        private static readonly DiceVector _axisZ = new DiceVector(Zero, Zero, One);
        private static readonly DiceVector _anyVector = new DiceVector(FirstValue, SecondValue, ThirdValue);

        [Fact]
        public void Constructor_AnyValues_KeepsTheDegrees()
        {
            var rotation = new FaceUpRotation(_axisZ, QuarterTurn);

            Assert.Equal(QuarterTurn, rotation.Degrees);
        }

        [Fact]
        public void Constructor_AnyValues_KeepsTheAxis()
        {
            var rotation = new FaceUpRotation(_axisZ, QuarterTurn);

            Assert.Same(_axisZ, rotation.Axis);
        }

        [Fact]
        public void Rotate_QuarterTurnAroundZ_TurnsTheXAxisIntoTheYAxis()
        {
            var rotation = new FaceUpRotation(_axisZ, QuarterTurn);

            DiceVector vectorResult = rotation.Rotate(_axisX).Round(RoundingDecimals);

            Assert.Equivalent(_axisY, vectorResult);
        }

        [Fact]
        public void Rotate_QuarterTurnAroundX_TurnsTheYAxisIntoTheZAxis()
        {
            var rotation = new FaceUpRotation(_axisX, QuarterTurn);

            DiceVector vectorResult = rotation.Rotate(_axisY).Round(RoundingDecimals);

            Assert.Equivalent(_axisZ, vectorResult);
        }

        [Fact]
        public void Rotate_HalfTurnAroundZ_TurnsTheXAxisToTheOtherSide()
        {
            DiceVector vectorExpected = _axisX.Negate();
            var rotation = new FaceUpRotation(_axisZ, HalfTurn);

            DiceVector vectorResult = rotation.Rotate(_axisX).Round(RoundingDecimals);

            Assert.Equivalent(vectorExpected, vectorResult);
        }

        [Fact]
        public void Rotate_NoTurn_KeepsTheVector()
        {
            DiceVector vectorExpected = _anyVector.Round(RoundingDecimals);
            var rotation = new FaceUpRotation(_axisY, NoTurn);

            DiceVector vectorResult = rotation.Rotate(_anyVector).Round(RoundingDecimals);

            Assert.Equivalent(vectorExpected, vectorResult);
        }

        [Fact]
        public void Rotate_FullTurn_KeepsTheVector()
        {
            DiceVector vectorExpected = _anyVector.Round(RoundingDecimals);
            var rotation = new FaceUpRotation(_axisX, FullTurn);

            DiceVector vectorResult = rotation.Rotate(_anyVector).Round(RoundingDecimals);

            Assert.Equivalent(vectorExpected, vectorResult);
        }

        [Fact]
        public void Rotate_VectorOnTheAxis_KeepsTheVector()
        {
            var rotation = new FaceUpRotation(_axisZ, QuarterTurn);

            DiceVector vectorResult = rotation.Rotate(_axisZ).Round(RoundingDecimals);

            Assert.Equivalent(_axisZ, vectorResult);
        }

        [Fact]
        public void Rotate_TwoQuarterTurns_EndLikeAHalfTurn()
        {
            var quarterTurn = new FaceUpRotation(_axisY, QuarterTurn);
            DiceVector vectorExpected = new FaceUpRotation(_axisY, HalfTurn).Rotate(_anyVector).Round(RoundingDecimals);

            DiceVector vectorResult = quarterTurn.Rotate(quarterTurn.Rotate(_anyVector)).Round(RoundingDecimals);

            Assert.Equivalent(vectorExpected, vectorResult);
        }
    }
}
