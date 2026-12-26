using System.ServiceModel;
using TwoFactorFault = YachtDice.TwoFactorManagementServiceReference.ServiceFault;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Common behavior of the gateways that share the reference <c>TwoFactorManagementServiceReference</c>: it reads the
    /// error code of the faults of those services.
    /// </summary>
    /// <typeparam name="TClient">Type of the generated WCF client that the gateway uses.</typeparam>
    /// <typeparam name="TChannel">Service contract of the generated WCF client.</typeparam>
    public abstract class TwoFactorGatewayBase<TClient, TChannel> : GatewayBase<TClient, TChannel>
        where TClient : ClientBase<TChannel>, new()
        where TChannel : class
    {
        /// <inheritdoc />
        protected override GatewayErrorCode GetErrorCode(FaultException fault)
        {
            var typedFault = fault as FaultException<TwoFactorFault>;

            return GatewayErrorCodeParser.Parse(typedFault?.Detail.Code);
        }
    }
}
