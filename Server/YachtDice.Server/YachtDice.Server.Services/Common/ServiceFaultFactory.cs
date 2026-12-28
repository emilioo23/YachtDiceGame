using System;
using System.Globalization;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services.Common
{
    using Contracts = YachtDice.Server.Contracts;
    using LogicLogging = YachtDice.Server.Logic.Logging;

    /// <summary>
    /// Creates the faults that the services send to the client and writes the reason of each one in the log. The
    /// fault never includes the stack trace.
    /// </summary>
    internal sealed class ServiceFaultFactory
    {
        private readonly LogicLogging.AppLogger _logger;

        /// <summary>
        /// Initializes the factory with the logger of the service, so the log tells which service failed.
        /// </summary>
        /// <param name="logger">Logger of the service.</param>
        public ServiceFaultFactory(LogicLogging.AppLogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Creates the fault of an operation that arrived without its data.
        /// </summary>
        /// <param name="operationName">Name of the service operation, for the log.</param>
        /// <returns>The fault to throw.</returns>
        public FaultException<Contracts.ServiceFault> CreateMissingData(string operationName)
        {
            _logger.Warning(Describe(LogMessages.NullDataLogFormat, operationName));

            return Create(Contracts.ServiceErrorCode.ValidationFailed, LogMessages.ServiceNullDataMessage);
        }

        /// <summary>
        /// Creates the fault of a guest who uses the name of an account.
        /// </summary>
        /// <param name="operationName">Name of the service operation, for the log.</param>
        /// <returns>The fault to throw.</returns>
        public FaultException<Contracts.ServiceFault> CreateAccountName(string operationName)
        {
            _logger.Warning(Describe(LogMessages.AccountNameLogFormat, operationName));

            return Create(Contracts.ServiceErrorCode.ValidationFailed, LogMessages.AccountNameMessage);
        }

        /// <summary>
        /// Creates the fault of an operation that failed because of the database.
        /// </summary>
        /// <param name="exception">Failure to write in the log.</param>
        /// <param name="operationName">Name of the service operation, for the log.</param>
        /// <returns>The fault to throw.</returns>
        public FaultException<Contracts.ServiceFault> CreateDatabase(Exception exception, string operationName)
        {
            _logger.Error(exception, Describe(LogMessages.DatabaseLogFormat, operationName));

            return Create(Contracts.ServiceErrorCode.DatabaseUnavailable, LogMessages.DatabaseFaultMessage);
        }

        /// <summary>
        /// Creates the fault of an operation whose data is not valid.
        /// </summary>
        /// <param name="exception">Failure to write in the log.</param>
        /// <param name="operationName">Name of the service operation, for the log.</param>
        /// <returns>The fault to throw.</returns>
        public FaultException<Contracts.ServiceFault> CreateInvalidData(Exception exception, string operationName)
        {
            _logger.Error(exception, Describe(LogMessages.InvalidDataLogFormat, operationName));

            return Create(Contracts.ServiceErrorCode.ValidationFailed, LogMessages.ServiceInvalidDataMessage);
        }

        /// <summary>
        /// Creates the fault of an operation that failed for a reason that was not foreseen.
        /// </summary>
        /// <param name="exception">Failure to write in the log.</param>
        /// <param name="operationName">Name of the service operation, for the log.</param>
        /// <returns>The fault to throw.</returns>
        public FaultException<Contracts.ServiceFault> CreateUnexpected(Exception exception, string operationName)
        {
            _logger.Error(exception, Describe(LogMessages.UnexpectedLogFormat, operationName));

            return Create(Contracts.ServiceErrorCode.UnexpectedError, LogMessages.UnexpectedFaultMessage);
        }

        /// <summary>
        /// Creates the fault of a session that ended because the player logged in from another place.
        /// </summary>
        /// <param name="operationName">Name of the service operation, for the log.</param>
        /// <returns>The fault to throw.</returns>
        public FaultException<Contracts.ServiceFault> CreateSessionReplaced(string operationName)
        {
            _logger.Warning(Describe(LogMessages.RejectedSessionLogFormat, operationName));

            return Create(Contracts.ServiceErrorCode.SessionReplaced, LogMessages.SessionReplacedMessage);
        }

        /// <summary>
        /// Creates the fault of a session that is unknown or that ended.
        /// </summary>
        /// <param name="operationName">Name of the service operation, for the log.</param>
        /// <returns>The fault to throw.</returns>
        public FaultException<Contracts.ServiceFault> CreateSessionExpired(string operationName)
        {
            _logger.Warning(Describe(LogMessages.RejectedSessionLogFormat, operationName));

            return Create(Contracts.ServiceErrorCode.SessionExpired, LogMessages.SessionExpiredMessage);
        }

        private static FaultException<Contracts.ServiceFault> Create(Contracts.ServiceErrorCode code, string message)
        {
            var fault = new Contracts.ServiceFault
            {
                Code = code,
                Message = message
            };

            return new FaultException<Contracts.ServiceFault>(fault, new FaultReason(message));
        }

        private static string Describe(string logFormat, string operationName)
        {
            return string.Format(CultureInfo.InvariantCulture, logFormat, operationName);
        }
    }
}