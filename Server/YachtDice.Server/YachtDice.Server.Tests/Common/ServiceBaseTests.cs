using System;
using System.ServiceModel;
using Xunit;
using YachtDice.Server.Contracts;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Logic.Security;
using YachtDice.Server.Services.Common;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Common
{
    /// <summary>
    /// The common behavior of the services: the session decides who calls, a guest cannot use the name of an
    /// account, and every failure reaches the client as a fault with a code instead of an exception.
    /// </summary>
    public class ServiceBaseTests
    {
        private const string PlayerName = "gabrielhernandez";
        private const string AccountName = "emilioo23";
        private const string GuestName = "Invitado";
        private const string UnknownToken = "token-inventado";
        private const string NoToken = "";
        private const string OperationResult = "done";
        private const string FailureMessage = "The operation failed.";
        private const int AccountId = 7;

        private readonly SessionRegistry _sessions = new SessionRegistry();
        private readonly InMemoryFriendLookup _playerIds = new InMemoryFriendLookup();
        private readonly InMemoryService _service;

        private Exception _failure;

        /// <summary>
        /// Prepares a service whose sessions are kept in memory and with one registered account.
        /// </summary>
        public ServiceBaseTests()
        {
            _playerIds.AddAccount(AccountName, AccountId);
            _service = new InMemoryService(new SessionAccess(_sessions, _playerIds));
        }

        [Fact]
        public void FindCaller_TokenOfAStartedSession_ReturnsThePlayerOfTheSession()
        {
            string token = _sessions.Start(PlayerName);

            string callerResult = _service.FindCaller(token, AccountName);

            Assert.Equal(PlayerName, callerResult);
        }

        [Fact]
        public void FindCaller_GuestWithAFreeName_ReturnsTheGuestName()
        {
            string callerResult = _service.FindCaller(NoToken, GuestName);

            Assert.Equal(GuestName, callerResult);
        }

        [Fact]
        public void FindCaller_GuestWithTheNameOfAnAccount_SendsAValidationFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.ValidationFailed;

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.FindCaller(NoToken, AccountName));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void FindCaller_GuestWithTheNameOfAnAccountInOtherCase_SendsAValidationFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.ValidationFailed;

            ServiceErrorCode codeResult =
                ReadFaultCode(() => _service.FindCaller(NoToken, AccountName.ToUpperInvariant()));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void FindCaller_UnknownToken_SendsASessionExpiredFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.SessionExpired;

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.FindCaller(UnknownToken, GuestName));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void FindCaller_TokenOfASessionStartedAgainElsewhere_SendsASessionReplacedFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.SessionReplaced;
            string oldToken = _sessions.Start(PlayerName);
            _sessions.Start(PlayerName);

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.FindCaller(oldToken, GuestName));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void FindCaller_TokenOfAnEndedSession_SendsASessionExpiredFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.SessionExpired;
            string token = _sessions.Start(PlayerName);
            _sessions.EndSessions(PlayerName);

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.FindCaller(token, GuestName));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void FindCaller_NullGuestName_SendsAValidationFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.ValidationFailed;

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.FindCaller(NoToken, null));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void FindCaller_GuestWhileTheDatabaseIsDown_SendsADatabaseFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.DatabaseUnavailable;
            var brokenFinder = new InMemoryPlayerIdFinder { IsBroken = true };
            var service = new InMemoryService(new SessionAccess(_sessions, brokenFinder));

            ServiceErrorCode codeResult = ReadFaultCode(() => service.FindCaller(NoToken, GuestName));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void RunForPlayer_TokenOfAStartedSession_GivesThePlayerToTheOperation()
        {
            string token = _sessions.Start(PlayerName);

            string receivedNameResult = _service.RunForPlayer(token, playerName => playerName);

            Assert.Equal(PlayerName, receivedNameResult);
        }

        [Fact]
        public void RunForPlayer_TokenOfARenamedPlayer_GivesTheNewNameToTheOperation()
        {
            string token = _sessions.Start(PlayerName);
            _sessions.RenamePlayer(PlayerName, AccountName);

            string receivedNameResult = _service.RunForPlayer(token, playerName => playerName);

            Assert.Equal(AccountName, receivedNameResult);
        }

        [Fact]
        public void RunForPlayer_UnknownToken_SendsASessionExpiredFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.SessionExpired;

            ServiceErrorCode codeResult =
                ReadFaultCode(() => _service.RunForPlayer(UnknownToken, playerName => playerName));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void RunForPlayer_NullToken_SendsASessionExpiredFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.SessionExpired;

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.RunForPlayer(null, playerName => playerName));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void RunForPlayer_OperationRejectsTheData_SendsAValidationFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.ValidationFailed;
            string token = _sessions.Start(PlayerName);
            _failure = new ArgumentException(FailureMessage);

            ServiceErrorCode codeResult = ReadFaultCode(
                () => _service.RunForPlayer(token, playerName => FailAsConfigured()));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void RunWithData_DataPresent_ReturnsTheResultOfTheOperation()
        {
            string textResult = _service.RunWithData(PlayerName, () => OperationResult);

            Assert.Equal(OperationResult, textResult);
        }

        [Fact]
        public void RunWithData_NullData_SendsAValidationFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.ValidationFailed;

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.RunWithData(null, () => OperationResult));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void RunWithData_DatabaseFails_SendsADatabaseFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.DatabaseUnavailable;
            _failure = new DataAccessException(FailureMessage);

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.RunWithData(PlayerName, FailAsConfigured));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void RunWithData_UnexpectedFailure_SendsAnUnexpectedFault()
        {
            ServiceErrorCode codeExpected = ServiceErrorCode.UnexpectedError;
            _failure = new InvalidOperationException(FailureMessage);

            ServiceErrorCode codeResult = ReadFaultCode(() => _service.RunWithData(PlayerName, FailAsConfigured));

            Assert.Equal(codeExpected, codeResult);
        }

        [Fact]
        public void RunWithData_UnexpectedFailure_HidesTheMessageOfTheException()
        {
            _failure = new InvalidOperationException(FailureMessage);

            var fault = (FaultException<ServiceFault>)Record.Exception(
                () => _service.RunWithData(PlayerName, FailAsConfigured));

            Assert.DoesNotContain(FailureMessage, fault.Detail.Message);
        }

        private static ServiceErrorCode ReadFaultCode(Func<string> call)
        {
            var fault = (FaultException<ServiceFault>)Record.Exception(() => call());

            return fault.Detail.Code;
        }

        private string FailAsConfigured()
        {
            if (_failure != null)
            {
                throw _failure;
            }

            return OperationResult;
        }
    }
}
