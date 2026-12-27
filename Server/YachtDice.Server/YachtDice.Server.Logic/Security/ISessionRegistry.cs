namespace YachtDice.Server.Logic.Security
{
    /// <summary>
    /// Everything that the services do with the sessions of the players. It only joins the small interfaces of
    /// each use, so the services share one dependency instead of three.
    /// </summary>
    public interface ISessionRegistry : ISessionReader, ISessionStarter, ISessionUpdater
    {
    }
}
