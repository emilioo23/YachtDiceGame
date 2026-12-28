using System.ServiceModel;
using Xunit;
using YachtDice.Gateway;
using PlayerReference = YachtDice.PlayerServiceReference;
using RoomReference = YachtDice.RoomServiceReference;

namespace YachtDice.Client.Tests.Gateway
{
    /// <summary>
    /// Error codes that the client reads from the faults of the server.
    /// </summary>
    public class GatewayErrorCodeParserTests
    {
        private const string FaultReason = "The request failed.";

        [Fact]
        public void Parse_FaultOfTheRoomService_ReturnsItsCode()
        {
            var detail = new RoomReference.ServiceFault { Code = RoomReference.ServiceErrorCode.SessionExpired };

            GatewayErrorCode errorCodeResult = GatewayErrorCodeParser.Parse(CreateFault(detail));

            Assert.Equal(GatewayErrorCode.SessionExpired, errorCodeResult);
        }

        [Fact]
        public void Parse_FaultOfThePlayerService_ReturnsItsCode()
        {
            var detail = new PlayerReference.ServiceFault
            {
                Code = PlayerReference.ServiceErrorCode.DatabaseUnavailable
            };

            GatewayErrorCode errorCodeResult = GatewayErrorCodeParser.Parse(CreateFault(detail));

            Assert.Equal(GatewayErrorCode.DatabaseUnavailable, errorCodeResult);
        }

        [Fact]
        public void Parse_FaultWithoutDetail_ReturnsUnexpectedError()
        {
            var fault = new FaultException(FaultReason);

            GatewayErrorCode errorCodeResult = GatewayErrorCodeParser.Parse(fault);

            Assert.Equal(GatewayErrorCode.UnexpectedError, errorCodeResult);
        }

        [Fact]
        public void Parse_FaultWithAnotherDetail_ReturnsUnexpectedError()
        {
            GatewayErrorCode errorCodeResult = GatewayErrorCodeParser.Parse(CreateFault(FaultReason));

            Assert.Equal(GatewayErrorCode.UnexpectedError, errorCodeResult);
        }

        private static FaultException CreateFault<TDetail>(TDetail detail)
        {
            return new FaultException<TDetail>(detail, new FaultReason(FaultReason));
        }
    }
}
