using System;
using System.Collections.Generic;
using YachtDice.Client.Logic.Logging;

namespace YachtDice.Client.Logic.Dice
{
    /// <summary>
    /// Where each face of the cube is and the turn that leaves a face on top. The faces that are opposite add
    /// seven, as in a real die.
    /// </summary>
    public static class DiceFaceOrientation
    {
        /// <summary>
        /// Value of the first face of a die.
        /// </summary>
        public const int FirstFace = DiceFaces.One;

        /// <summary>
        /// Value of the last face of a die.
        /// </summary>
        public const int LastFace = DiceFaces.Six;

        private const double NoTurnDegrees = 0;
        private const double QuarterTurnDegrees = 90;
        private const double HalfTurnDegrees = 180;

        private static readonly DiceVector _xAxis = new DiceVector(1, 0, 0);
        private static readonly DiceVector _yAxis = new DiceVector(0, 1, 0);
        private static readonly DiceVector _zAxis = new DiceVector(0, 0, 1);

        private static readonly Dictionary<int, DiceVector> _normals = new Dictionary<int, DiceVector>
        {
            { DiceFaces.One, _yAxis },
            { DiceFaces.Two, _zAxis },
            { DiceFaces.Three, _xAxis },
            { DiceFaces.Four, _xAxis.Negate() },
            { DiceFaces.Five, _zAxis.Negate() },
            { DiceFaces.Six, _yAxis.Negate() }
        };

        private static readonly Dictionary<int, FaceUpRotation> _faceUpRotations =
            new Dictionary<int, FaceUpRotation>
            {
                { DiceFaces.One, new FaceUpRotation(_yAxis, NoTurnDegrees) },
                { DiceFaces.Two, new FaceUpRotation(_xAxis, -QuarterTurnDegrees) },
                { DiceFaces.Three, new FaceUpRotation(_zAxis, QuarterTurnDegrees) },
                { DiceFaces.Four, new FaceUpRotation(_zAxis, -QuarterTurnDegrees) },
                { DiceFaces.Five, new FaceUpRotation(_xAxis, QuarterTurnDegrees) },
                { DiceFaces.Six, new FaceUpRotation(_xAxis, HalfTurnDegrees) }
            };

        /// <summary>
        /// Gets the direction that a face points to when the die is in its model position, with the face one on
        /// top.
        /// </summary>
        /// <param name="face">Value of the face, from one to six.</param>
        /// <returns>The direction that goes out of the face.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is not a face of a die.</exception>
        public static DiceVector GetNormal(int face)
        {
            DiceVector normal;

            if (!_normals.TryGetValue(face, out normal))
            {
                throw new ArgumentOutOfRangeException(nameof(face), LogMessages.InvalidFaceMessage);
            }

            return normal;
        }

        /// <summary>
        /// Gets the turn that leaves a face on top of the die.
        /// </summary>
        /// <param name="face">Value of the face, from one to six.</param>
        /// <returns>The rotation to apply to the cube in its model position.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is not a face of a die.</exception>
        public static FaceUpRotation GetFaceUp(int face)
        {
            FaceUpRotation rotation;

            if (!_faceUpRotations.TryGetValue(face, out rotation))
            {
                throw new ArgumentOutOfRangeException(nameof(face), LogMessages.InvalidFaceMessage);
            }

            return rotation;
        }
    }
}
