using System.ServiceModel;

namespace YachtDice.Server.Contracts.Friends
{
    /// <summary>
    /// Operation that lets a player report another player.
    /// </summary>
    [ServiceContract(Namespace = ServiceNamespaces.Contracts)]
    public interface IReportService
    {
        /// <summary>
        /// Reports another player who finished a game with the player in the last day or who plays the same game
        /// now.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player who reports.</param>
        /// <param name="report">Name of the player who is reported, the reason and an optional comment.</param>
        /// <returns>Outcome of the report.</returns>
        [OperationContract]
        [FaultContract(typeof(ServiceFault))]
        ReportResultCode ReportPlayer(string sessionToken, PlayerReport report);
    }
}
