namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Everything that the room service does with the rooms. It only joins the small interfaces of each use, so
    /// the service receives one dependency instead of seven.
    /// </summary>
    public interface IRoomOperations :
        IRoomQueries,
        IRoomEntry,
        IRoomSearch,
        IRoomExit,
        IRoomCleanup,
        IRoomPreparation,
        IRoomHosting
    {
    }
}
