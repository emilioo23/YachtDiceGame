using YachtDice.Server.Logic.Security;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Rolls dice with a cryptographically secure generator, so nobody can predict the next values. It keeps
    /// no state, so several games can share it at the same time.
    /// </summary>
    public sealed class RandomDieRoller : IDieRoller
    {
        /// <summary>
        /// Rolls one die.
        /// </summary>
        /// <returns>A value from one to six.</returns>
        public int Roll()
        {
            return SecureCodes.Next(DiceHand.MinimumFaceValue, DiceHand.MaximumFaceValue + 1);
        }
    }
}
