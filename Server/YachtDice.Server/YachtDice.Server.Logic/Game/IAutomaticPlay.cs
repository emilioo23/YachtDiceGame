namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Plays the turns that no person plays: the ones that ran out of time and the ones of the computer players.
    /// </summary>
    public interface IAutomaticPlay
    {
        /// <summary>
        /// Plays the turn of the current player because the time is over. Nothing happens if the turn
        /// already changed, which means that the player played in time.
        /// </summary>
        /// <param name="turn">Turn that ran out of time, with the code of its room and its number.</param>
        /// <returns>The state of the game after the move, or the reason why nothing was done.</returns>
        /// <exception cref="System.ArgumentNullException">The turn is null.</exception>
        GameActionResult AutoPlay(GameTurn turn);

        /// <summary>
        /// Plays one move of the computer player whose turn it is, if the turn did not change meanwhile.
        /// </summary>
        /// <param name="turn">Room and number of the turn of the computer player.</param>
        /// <returns>The state after the move, or the reason why the move was not played.</returns>
        GameActionResult PlayComputerMove(GameTurn turn);
    }
}
