using System;

namespace YachtDice.Client.Logic.Game
{
    /// <summary>
    /// The dice that the player decided to keep before the next roll.
    /// </summary>
    public sealed class HeldDiceSelection
    {
        /// <summary>
        /// Number of dice that a player rolls.
        /// </summary>
        public const int DiceCount = 5;

        private readonly bool[] _held = new bool[DiceCount];

        /// <summary>
        /// Tells whether a die is held.
        /// </summary>
        /// <param name="dieIndex">Position of the die, from zero to four.</param>
        /// <returns>True if the die is held.</returns>
        public bool IsHeld(int dieIndex)
        {
            return _held[dieIndex];
        }

        /// <summary>
        /// Holds a die that is free, or frees a die that is held.
        /// </summary>
        /// <param name="dieIndex">Position of the die, from zero to four.</param>
        /// <param name="canHold">False when holding is not allowed, for example before the first roll.</param>
        /// <returns>True if the selection changed.</returns>
        public bool Toggle(int dieIndex, bool canHold)
        {
            if (canHold)
            {
                _held[dieIndex] = !_held[dieIndex];
            }

            return canHold;
        }

        /// <summary>
        /// Frees all the dice, for example when the turn changes.
        /// </summary>
        public void Clear()
        {
            Array.Clear(_held, 0, _held.Length);
        }

        /// <summary>
        /// Gets a copy of the selection, with one value for each die, as the server expects it.
        /// </summary>
        /// <returns>True for each die that is held.</returns>
        public bool[] ToArray()
        {
            return (bool[])_held.Clone();
        }
    }
}
