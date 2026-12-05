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
        private const int RuleRejectedNumber = 547;
        private const int DatabaseNotOpenedNumber = 4060;
        private const int LoginFailedNumber = 18456;

        private static readonly Dictionary<int, string> _causes = new Dictionary<int, string>
        {
            { ConnectionFailedNumber, LogMessages.SqlServerUnreachableText },
            { TimeoutNumber, LogMessages.SqlTimeoutText },
            { ServerNotFoundNumber, LogMessages.SqlServerUnreachableText },
            { NetworkPathNotFoundNumber, LogMessages.SqlServerUnreachableText },
            { MissingColumnNumber, LogMessages.SqlMissingColumnText },
            { MissingTableNumber, LogMessages.SqlMissingTableText },
            { PermissionDeniedNumber, LogMessages.SqlPermissionDeniedText },
            { RuleRejectedNumber, LogMessages.SqlRuleRejectedText },
            { DatabaseNotOpenedNumber, LogMessages.SqlDatabaseNotOpenedText },
            { LoginFailedNumber, LogMessages.SqlLoginFailedText }
        };

        /// <summary>
        /// Builds the text that explains the error of SQL Server.
        /// </summary>
        /// <param name="number">Number of the SQL Server error.</param>
        /// <returns>The cause of the error and its number.</returns>
        public static string Describe(int number)
        {
            string cause;

            if (!_causes.TryGetValue(number, out cause))
            {
                cause = LogMessages.SqlOtherErrorText;
            }

            return string.Format(CultureInfo.InvariantCulture, LogMessages.SqlErrorFormat, cause, number);
        }

        /// <summary>
        /// Builds the text that explains the error of SQL Server that caused a failure, if there is one.
        /// </summary>
        /// <param name="cause">Original cause of the failure.</param>
        /// <returns>The explanation, or an empty text when the cause is not an error of SQL Server.</returns>
        public static string DescribeCause(Exception cause)
        {
            var sqlException = cause as SqlException;
            string description = string.Empty;

            if (sqlException != null)
            {
                description = Describe(sqlException.Number);
            }

            return description;
        }
    }
}
