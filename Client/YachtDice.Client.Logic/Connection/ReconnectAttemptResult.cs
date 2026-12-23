namespace YachtDice.Client.Logic.Connection
{
    /// <summary>
    /// What happened in one attempt to get back the connection of a match.
    /// </summary>
    public enum ReconnectAttemptResult
    {
        /// <summary>
        /// The connection did not come back, but trying again later can work.
        /// </summary>
        Failed,

        /// <summary>
        /// The connection came back.
        /// </summary>
        Restored,

        /// <summary>
        /// The server answered that the session of the player ended, so trying again cannot work.
        /// </summary>
        SessionEnded
    }
}
