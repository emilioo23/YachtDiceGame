namespace YachtDice.Utils
{
    /// <summary>
    /// Sound effects of the game. Each value is the name of a file in Resources/Sounds.
    /// </summary>
    public enum SoundEffect
    {
        /// <summary>
        /// Sound of a pressed button.
        /// </summary>
        Click,

        /// <summary>
        /// Sound of the dice when they are rolled.
        /// </summary>
        DiceRoll,

        /// <summary>
        /// Sound of a category that is scored.
        /// </summary>
        Score,

        /// <summary>
        /// Sound of a Yacht, five dice with the same value.
        /// </summary>
        Yacht,

        /// <summary>
        /// Sound that tells the player that the turn has started.
        /// </summary>
        YourTurn,

        /// <summary>
        /// Sound of the end of the game.
        /// </summary>
        GameOver
    }
}
