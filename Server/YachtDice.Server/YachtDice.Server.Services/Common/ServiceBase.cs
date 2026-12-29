using System;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services.Common
{
    using Contracts = YachtDice.Server.Contracts;
    using DataExceptions = YachtDice.Server.Data.Exceptions;
    using LogicFriends = YachtDice.Server.Logic.Friends;
    using LogicLogging = YachtDice.Server.Logic.Logging;
    using LogicSecurity = YachtDice.Server.Logic.Security;

    /// <summary>
    /// Common behavior of the services: it runs each operation and converts any failure into a
    /// <see cref="Contracts.ServiceFault"/> that never includes the stack trace. The full error goes to the log.
    /// </summary>
    public abstract class ServiceBase
    {
        private readonly LogicLogging.AppLogger _logger;
        private readonly SessionAccess _access;
        private readonly ServiceFaultFactory _faults;

        /// <summary>
        /// Initializes the service with the sessions and its logger with the type that inherits from this class.
        /// </summary>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">The parameter is null.</exception>
        protected ServiceBase(SessionAccess access)
        {
            _access = access
                ?? throw new ArgumentNullException(nameof(access), LogMessages.ServiceNullSessionsMessage);
            _logger = new LogicLogging.AppLogger(GetType());
            _faults = new ServiceFaultFactory(_logger);
        }

        /// <summary>
        /// Gets the sessions of the players, for the services that start or end them.
        /// </summary>
        protected LogicSecurity.ISessionRegistry Sessions => _access.Sessions;

        /// <summary>
        /// Runs a synchronous operation and converts any failure into a fault for the client.
        /// </summary>
        /// <typeparam name="TData">Type of the data received from the client.</typeparam>
        /// <typeparam name="TResult">Type of the answer of the operation.</typeparam>
        /// <param name="data">Data received from the client.</param>
        /// <param name="operation">Operation to run.</param>
        /// <param name="operationName">Name of the service operation, filled by the compiler, for the log.</param>
        /// <returns>The answer of the operation.</returns>
        protected TResult Execute<TData, TResult>(
            TData data,
            Func<TResult> operation,
            [CallerMemberName] string operationName = "")
            where TData : class
        {
            RejectMissingData(data, operationName);

            return Run(operation, operationName);
        }

        /// <summary>
        /// Runs a synchronous operation that gives no answer and converts any failure into a fault for the client.
        /// </summary>
        /// <typeparam name="TData">Type of the data received from the client.</typeparam>
        /// <param name="data">Data received from the client.</param>
        /// <param name="operation">Operation to run.</param>
        /// <param name="operationName">Name of the service operation, filled by the compiler, for the log.</param>
        protected void Execute<TData>(TData data, Action operation, [CallerMemberName] string operationName = "")
            where TData : class
        {
            Execute(data, () => RunOperation(operation), operationName);
        }

        /// <summary>
        /// Runs a synchronous operation that needs no data from the client and converts any failure into a fault.
        /// </summary>
        /// <typeparam name="TResult">Type of the answer of the operation.</typeparam>
        /// <param name="operation">Operation to run.</param>
        /// <param name="operationName">Name of the service operation, filled by the compiler, for the log.</param>
        /// <returns>The answer of the operation.</returns>
        protected TResult Execute<TResult>(Func<TResult> operation, [CallerMemberName] string operationName = "")
        {
            return Run(operation, operationName);
        }

        /// <summary>
        /// Runs an operation for the player who owns the session token. A token that is unknown or that ended is
        /// rejected with a fault, so nobody can act in the name of another player.
        /// </summary>
        /// <typeparam name="TResult">Type of the result.</typeparam>
        /// <param name="sessionToken">Token that the client received when the player logged in.</param>
        /// <param name="operation">Operation that receives the name of the player of the session.</param>
        /// <param name="operationName">Name of the operation, for the log.</param>
        /// <returns>The result of the operation.</returns>
        protected TResult ExecuteForPlayer<TResult>(
            string sessionToken,
            Func<string, TResult> operation,
            [CallerMemberName] string operationName = "")
        {
            string playerName = FindSessionPlayer(sessionToken, operationName);

            return Run(() => operation(playerName), operationName);
        }

        /// <summary>
        /// Gets the name of the player who calls an operation that a guest can also use. With a session token,
        /// the name is the one of the session; without it, the player is a guest and keeps the name it sent,
        /// unless the name belongs to an account, so a guest cannot act in the name of a registered player.
        /// </summary>
        /// <param name="sessionToken">Token of the session, or an empty text for a guest.</param>
        /// <param name="guestName">Name that the guest wants to show.</param>
        /// <param name="operationName">Name of the operation, for the log.</param>
        /// <returns>The name of the player who calls.</returns>
        protected string ResolvePlayerName(
            string sessionToken,
            string guestName,
            [CallerMemberName] string operationName = "")
        {
            string playerName = guestName;

            if (!string.IsNullOrEmpty(sessionToken))
            {
                playerName = FindSessionPlayer(sessionToken, operationName);
            }
            else if (_access.PlayerIdFinder.FindPlayerId(guestName) != LogicFriends.FriendshipService.NoPlayerId)
            {
                throw _faults.CreateRegisteredNameFault(operationName);
            }

            return playerName;
        }

        /// <summary>
        /// Gets the text that identifies a player in the log: the identifier of the account or a generic text.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The text to write in the log.</returns>
        protected string DescribePlayer(string displayName)
        {
            return LogicLogging.PlayerLogName.Describe(_logger, _access.PlayerIdFinder, displayName);
        }

        /// <summary>
        /// Writes an informative line in the log of the server.
        /// </summary>
        /// <param name="message">Text to write. It must not include passwords or codes.</param>
        protected void LogInfo(string message)
        {
            _logger.Info(message);
        }

        private string FindSessionPlayer(string sessionToken, string operationName)
        {
            if (!Sessions.TryGetPlayerName(sessionToken, out string playerName))
            {
                throw CreateSessionFault(sessionToken, operationName);
            }

            return playerName;
        }

        private static bool RunOperation(Action operation)
        {
            operation();

            return true;
        }

        private void RejectMissingData<TData>(TData data, string operationName)
            where TData : class
        {
            if (data == null)
            {
                throw _faults.CreateMissingDataFault(operationName);
            }
        }

        private TResult Run<TResult>(Func<TResult> operation, string operationName)
        {
            TResult operationResult;

            try
            {
                operationResult = operation();
            }
            catch (FaultException)
            {
                throw;
            }
            catch (DataExceptions.DataAccessException ex)
            {
                throw _faults.CreateDatabaseFault(ex, operationName);
            }
            catch (ArgumentException ex)
            {
                throw _faults.CreateInvalidDataFault(ex, operationName);
            }
            catch (Exception ex)
            {
                throw _faults.CreateUnexpectedFault(ex, operationName);
            }

            return operationResult;
        }

        private FaultException<Contracts.ServiceFault> CreateSessionFault(string sessionToken, string operationName)
        {
            FaultException<Contracts.ServiceFault> fault;

            if (Sessions.WasReplaced(sessionToken))
            {
                fault = _faults.CreateSessionReplacedFault(operationName);
            }
            else
            {
                fault = _faults.CreateSessionExpiredFault(operationName);
            }

            return fault;
        }
    }
}