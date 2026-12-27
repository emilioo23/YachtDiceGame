using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Logging
{
    /// <summary>
    /// Tells in the log why SQL Server rejected an operation, so a database that does not exist, a login without
    /// permissions, a database without tables or with an old structure and a server that cannot be reached are told
    /// apart.
    /// </summary>
    public static class SqlErrorDescription
    {
        private const int ConnectionFailedNumber = -1;
        private const int TimeoutNumber = -2;
        private const int ServerNotFoundNumber = 2;
        private const int NetworkPathNotFoundNumber = 53;
        private const int MissingColumnNumber = 207;
        private const int MissingTableNumber = 208;
        private const int PermissionDeniedNumber = 229;
        private const int ConnectionWaitTimeoutNumber = 258;
        private const int RuleRejectedNumber = 547;
        private const int ConnectionRefusedNumber = 1225;
        private const int DatabaseNotOpenedNumber = 4060;
        private const int HostNotFoundNumber = 11001;
        private const int LoginFailedNumber = 18456;
        private const int LoginDisabledNumber = 18470;

        private static readonly Dictionary<int, string> _causes = new Dictionary<int, string>
        {
            { ConnectionFailedNumber, LogMessages.SqlServerUnreachableText },
            { TimeoutNumber, LogMessages.SqlTimeoutText },
            { ServerNotFoundNumber, LogMessages.SqlServerUnreachableText },
            { NetworkPathNotFoundNumber, LogMessages.SqlServerUnreachableText },
            { MissingColumnNumber, LogMessages.SqlMissingColumnText },
            { MissingTableNumber, LogMessages.SqlMissingTableText },
            { PermissionDeniedNumber, LogMessages.SqlPermissionDeniedText },
            { ConnectionWaitTimeoutNumber, LogMessages.SqlServerUnreachableText },
            { RuleRejectedNumber, LogMessages.SqlRuleRejectedText },
            { ConnectionRefusedNumber, LogMessages.SqlServerUnreachableText },
            { DatabaseNotOpenedNumber, LogMessages.SqlDatabaseNotOpenedText },
            { HostNotFoundNumber, LogMessages.SqlServerUnreachableText },
            { LoginFailedNumber, LogMessages.SqlLoginFailedText },
            { LoginDisabledNumber, LogMessages.SqlLoginDisabledText }
        };

        /// <summary>
        /// Builds the text that explains the error of SQL Server and writes its number, which is a public code of
        /// Microsoft and does not reveal users, tables or columns.
        /// </summary>
        /// <param name="errorNumber">Number of the SQL Server error.</param>
        /// <returns>The cause of the error and its number.</returns>
        public static string Describe(int errorNumber)
        {
            string cause;

            if (!_causes.TryGetValue(errorNumber, out cause))
            {
                cause = LogMessages.SqlOtherErrorText;
            }

            return string.Format(CultureInfo.InvariantCulture, LogMessages.SqlErrorFormat, cause, errorNumber);
        }

        /// <summary>
        /// Builds the text that explains the error of SQL Server that caused a failure, if there is one. The error
        /// is searched in the whole chain of inner exceptions, because when SQL Server cannot be reached the
        /// deepest cause is an error of the network and not the error of SQL Server.
        /// </summary>
        /// <param name="cause">Failure that was caught.</param>
        /// <returns>The explanation, or an empty text when no error of SQL Server caused the failure.</returns>
        public static string DescribeCause(Exception cause)
        {
            Exception currentCause = cause;

            while (currentCause != null && !(currentCause is SqlException))
            {
                currentCause = currentCause.InnerException;
            }

            var sqlException = currentCause as SqlException;
            string description = string.Empty;

            if (sqlException != null)
            {
                description = Describe(sqlException.Number);
            }

            return description;
        }
    }
}
