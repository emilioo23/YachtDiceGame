using System;
using System.ServiceModel;
using Xunit;
using YachtDice.Gateway;
using YachtDice.Utils;

namespace YachtDice.Client.Tests.Gateway
{
    /// <summary>
    /// Errors that the gateways throw for each failure of the connection.
    /// </summary>
    public class ConnectionFailureHandlerTests
    {
        private const string LogLine = "The server could not be reached.";

        private readonly AppLogger _logger = new AppLogger(typeof(ConnectionFailureHandlerTests));
        private readonly ConnectionFailureHandler _handler;

        /// <summary>
        /// Prepares a handler with the logger of the tests.
        /// </summary>
        public ConnectionFailureHandlerTests()
        {
            _handler = new ConnectionFailureHandler(_logger, LogLine);
        }

        [Fact]
        public void Constructor_NullLogger_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ConnectionFailureHandler(null, LogLine));
        }

        [Fact]
        public void Constructor_NullLogLine_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ConnectionFailureHandler(_logger, null));
        }

        [Fact]
        public void CreateException_ServerNotFound_SaysThatTheServerIsUnavailable()
        {
            GatewayException exceptionResult = _handler.CreateException(new EndpointNotFoundException());

            Assert.Equal(GatewayErrorCode.ServerUnavailable, exceptionResult.ErrorCode);
        }

        [Fact]
        public void CreateException_BrokenConnection_SaysThatTheConnectionWasLost()
        {
            GatewayException exceptionResult = _handler.CreateException(new CommunicationException());

            Assert.Equal(GatewayErrorCode.ConnectionLost, exceptionResult.ErrorCode);
        }

        [Fact]
        public void CreateException_ServerThatTakesTooLong_SaysThatTheServerIsUnavailable()
        {
            GatewayException exceptionResult = _handler.CreateException(new TimeoutException());

            Assert.Equal(GatewayErrorCode.ServerUnavailable, exceptionResult.ErrorCode);
        }

        [Fact]
        public void CreateTimedOutException_OpenConnection_SaysThatTheServerTimedOut()
        {
            GatewayException exceptionResult = _handler.CreateTimedOutException(new TimeoutException());

            Assert.Equal(GatewayErrorCode.ServerTimedOut, exceptionResult.ErrorCode);
        }

        [Fact]
        public void CreateException_AnyFailure_KeepsTheOriginalCause()
        {
            var causeExpected = new TimeoutException();

            GatewayException exceptionResult = _handler.CreateException(causeExpected);

            Assert.Same(causeExpected, exceptionResult.InnerException);
        }
    }
}
