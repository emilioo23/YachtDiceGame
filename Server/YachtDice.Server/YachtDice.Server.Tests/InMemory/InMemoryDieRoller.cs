using System.Collections.Generic;
using YachtDice.Server.Logic.Game;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Die roller that gives fixed values in order and starts again when it reaches the end, so the tests
    /// know the exact dice of every roll.
    /// </summary>
    internal sealed class InMemoryDieRoller : IDieRoller
    {
        private readonly IReadOnlyList<int> _values;
        private int _position;

        /// <summary>
        /// Initializes the source with the values that the dice will show, in order.
        /// </summary>
        /// <param name="values">Values of the dice; they start again from the first one when they run out.</param>
        public InMemoryDieRoller(params int[] values)
        {
            _values = values;
        }

        /// <summary>
        /// Gives the next fixed value, and starts again from the first one when they run out.
        /// </summary>
        /// <returns>The value of the die.</returns>
        public int Roll()
        {
            int faceValue = _values[_position % _values.Count];

            _position++;

            return faceValue;
        }
    }
}
