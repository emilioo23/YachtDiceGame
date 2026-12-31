using System;
using Xunit;
using YachtDice.Server.Logic.Logging;

namespace YachtDice.Server.Tests.Logging
{
    /// <summary>
    /// The log tells apart a database that cannot be opened, a missing table or column, a rule that rejects the
    /// data, a login without permissions or disabled and a SQL Server that cannot be reached.
    /// </summary>
    public class SqlErrorDescriptionTests
    {
        private const int DatabaseNotOpenedNumber = 4060;
        private const int MissingColumnNumber = 207;
        private const int MissingTableNumber = 208;
        private const int PermissionDeniedNumber = 229;
        private const int RuleRejectedNumber = 547;
        private const int ServerNotFoundNumber = 2;
        private const int ConnectionWaitTimeoutNumber = 258;
        private const int HostNotFoundNumber = 11001;
        private const int ConnectionRefusedNumber = 1225;
        private const int LoginDisabledNumber = 18470;
        private const int UnclassifiedNumber = 1205;
        private const string DatabaseNotOpenedExpected =
            " Database: the login cannot open the database; it does not exist or the login has no user in it" +
            " (SQL Server error 4060).";
        private const string MissingColumnExpected =
            " Database: a column of the database does not exist; a script of the database was not applied" +
            " (SQL Server error 207).";
        private const string MissingTableExpected =
            " Database: a table of the database does not exist (SQL Server error 208).";
        private const string PermissionDeniedExpected =
            " Database: the login has no permission for the operation (SQL Server error 229).";
        private const string RuleRejectedExpected =
            " Database: a rule of the database rejected the data; a script of the database was not applied" +
            " (SQL Server error 547).";
        private const string ServerNotFoundExpected =
            " Database: SQL Server cannot be reached; it is stopped or the network is down (SQL Server error 2).";
        private const string ConnectionWaitTimeoutExpected =
            " Database: SQL Server cannot be reached; it is stopped or the network is down (SQL Server error 258).";
        private const string HostNotFoundExpected =
            " Database: SQL Server cannot be reached; it is stopped or the network is down (SQL Server error 11001).";
        private const string ConnectionRefusedExpected =
            " Database: SQL Server cannot be reached; it is stopped or the network is down (SQL Server error 1225).";
        private const string LoginDisabledExpected =
            " Database: the login of the game is disabled in SQL Server (SQL Server error 18470).";
        private const string UnclassifiedExpected =
            " Database: SQL Server returned an error that is not classified (SQL Server error 1205).";

        [Theory]
        [InlineData(DatabaseNotOpenedNumber, DatabaseNotOpenedExpected)]
        [InlineData(MissingColumnNumber, MissingColumnExpected)]
        [InlineData(MissingTableNumber, MissingTableExpected)]
        [InlineData(PermissionDeniedNumber, PermissionDeniedExpected)]
        [InlineData(RuleRejectedNumber, RuleRejectedExpected)]
        [InlineData(ServerNotFoundNumber, ServerNotFoundExpected)]
        [InlineData(ConnectionWaitTimeoutNumber, ConnectionWaitTimeoutExpected)]
        [InlineData(HostNotFoundNumber, HostNotFoundExpected)]
        [InlineData(ConnectionRefusedNumber, ConnectionRefusedExpected)]
        [InlineData(LoginDisabledNumber, LoginDisabledExpected)]
        [InlineData(UnclassifiedNumber, UnclassifiedExpected)]
        public void Describe_SqlErrorNumber_WritesTheCauseAndTheNumber(int errorNumber, string textExpected)
        {
            string textResult = SqlErrorDescription.Describe(errorNumber);

            Assert.Equal(textExpected, textResult);
        }

        [Fact]
        public void DescribeCause_ExceptionThatIsNotFromSqlServer_WritesNothing()
        {
            string textResult = SqlErrorDescription.DescribeCause(new InvalidOperationException());

            Assert.Equal(string.Empty, textResult);
        }

        [Fact]
        public void DescribeCause_ChainWithoutErrorsOfSqlServer_WritesNothing()
        {
            var cause = new InvalidOperationException(string.Empty, new TimeoutException());

            string textResult = SqlErrorDescription.DescribeCause(cause);

            Assert.Equal(string.Empty, textResult);
        }
    }
}
