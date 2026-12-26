namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Keeps the games that are being played, one for each room, and applies the actions of the players. It only
    /// joins the small interfaces of each use, so the coordinator receives one dependency instead of four. Every
    /// method is thread-safe.
    /// </summary>
    public interface IGameManager : IGameLifecycle, IGamePlay, IAutomaticPlay, IGameAttendance
    {
    }
}
