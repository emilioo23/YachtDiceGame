using System.Collections.Generic;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Applies the moves of the players in the game of their room.
    /// </summary>
    public interface IGamePlay
    {
        /// <summary>
        /// Gets the state of the game of a room for a player who takes part in it.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        GameActionResult GetState(RoomMember member);

        /// <summary>
        /// Rolls the dice for the player whose turn it is.
        /// </summary>
        /// <param name="member">Room and identifier of the player who rolls.</param>
        /// <param name="heldDice">One value for each die: true if the die keeps its value.</param>
        /// <returns>The state of the game after the roll, or the reason why it was rejected.</returns>
        GameActionResult Roll(RoomMember member, IReadOnlyList<bool> heldDice);

        /// <summary>
        /// Writes the points of the current dice in a box and passes the turn.
        /// </summary>
        /// <param name="member">Room and identifier of the player who chooses the box.</param>
        /// <param name="category">Box to use.</param>
        /// <returns>The state of the game after the move, or the reason why it was rejected.</returns>
        GameActionResult Score(RoomMember member, ScoreCategory category);
    }
}
