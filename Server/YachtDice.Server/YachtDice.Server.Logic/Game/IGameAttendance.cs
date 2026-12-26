using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Keeps which players are connected to the game of their room and takes out the ones who do not come back.
    /// </summary>
    public interface IGameAttendance
    {
        /// <summary>
        /// Marks that a player is not connected to the game.
        /// </summary>
        /// <param name="member">Room and identifier of the player who left.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        GameActionResult MarkAbsent(RoomMember member);

        /// <summary>
        /// Marks that a player came back to the game.
        /// </summary>
        /// <param name="member">Room and identifier of the player who returned.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        GameActionResult MarkPresent(RoomMember member);

        /// <summary>
        /// Takes an absent player out of the game for good because the player did not come back in time. The
        /// player loses. If only one player is left, the game finishes and that player wins.
        /// </summary>
        /// <param name="member">Room and identifier of the player who did not return.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        GameActionResult Forfeit(RoomMember member);

        /// <summary>
        /// Removes a player from the game for good, for example because the host kicked the player.
        /// </summary>
        /// <param name="member">Room and identifier of the player to remove.</param>
        /// <returns>The state of the game, or the reason why it could not be read.</returns>
        GameActionResult Remove(RoomMember member);
    }
}
