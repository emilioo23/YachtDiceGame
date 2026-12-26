using System.Threading.Tasks;
using YachtDice.FriendServiceReference;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Single entry point of the client to the reports of players.
    /// </summary>
    public class ReportGateway : FriendGatewayBase<ReportServiceClient, IReportService>
    {
        /// <summary>
        /// Reports another player who finished a game with the player in the last day.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player who reports.</param>
        /// <param name="report">Name of the player who is reported, the reason and an optional comment.</param>
        /// <returns>Outcome of the report.</returns>
        public async Task<ReportResultCode> ReportPlayerAsync(string sessionToken, PlayerReport report)
        {
            ReportResultCode result = await ExecuteAsync(client => client.ReportPlayer(sessionToken, report));

            return result;
        }
    }
}
