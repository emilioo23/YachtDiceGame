using System;
using System.Data.Entity.Core;
using System.Data.Entity.Core.EntityClient;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using YachtDice.Server.Data.Configuration;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Runs the operations of the repositories inside a database context and converts the failures of Entity
    /// Framework into <see cref="DataAccessException"/>. The connection string comes from the environment of the
    /// server, so a missing variable is reported as a database failure and not as an unexpected error.
    /// </summary>
    internal static class DatabaseOperation
    {
        private const string PropertySeparator = ", ";
        private const string ServerVariable = "YACHTDICE_DB_SERVER";
        private const string UserVariable = "YACHTDICE_DB_USER";
        private const string PasswordVariable = "YACHTDICE_DB_PASSWORD";
        private const string DatabaseName = "YachtDiceDB";
        private const string ApplicationName = "YachtDice.Server";
        private const string ProviderName = "System.Data.SqlClient";
        private const string ModelMetadata = "res://YachtDice.Server.Data/YachtDiceContext.csdl"
            + "|res://YachtDice.Server.Data/YachtDiceContext.ssdl"
            + "|res://YachtDice.Server.Data/YachtDiceContext.msl";

        /// <summary>
        /// Reads data from the database.
        /// </summary>
        /// <typeparam name="TResult">Type of the data that is read.</typeparam>
        /// <param name="readData">Operation that reads the data from the context.</param>
        /// <param name="failureMessage">Description of the failure, for the logs.</param>
        /// <returns>The result of the query.</returns>
        /// <exception cref="DataAccessException">The database could not be queried.</exception>
        public static TResult Query<TResult>(Func<YachtDiceContext, TResult> readData, string failureMessage)
        {
            TResult queryResult;
            string connectionString = BuildConnectionString();

            try
            {
                using (var context = new YachtDiceContext(connectionString))
                {
                    queryResult = readData(context);
                }
            }
            catch (EntityException ex)
            {
                throw new DataAccessException(failureMessage, ex);
            }

            return queryResult;
        }

        /// <summary>
        /// Applies a change and saves it in the database.
        /// </summary>
        /// <param name="applyChanges">Operation that applies the changes to the context.</param>
        /// <param name="failureMessage">Description of the failure, for the logs.</param>
        /// <exception cref="ArgumentException">The data to save does not respect the model.</exception>
        /// <exception cref="DataAccessException">The change could not be saved.</exception>
        public static void Save(Action<YachtDiceContext> applyChanges, string failureMessage)
        {
            string connectionString = BuildConnectionString();

            try
            {
                using (var context = new YachtDiceContext(connectionString))
                {
                    applyChanges(context);
                    context.SaveChanges();
                }
            }
            catch (DbEntityValidationException ex)
            {
                string validationMessage = DescribeInvalidEntities(ex);

                throw new ArgumentException(validationMessage, ex);
            }
            catch (Exception ex) when (IsDatabaseFailure(ex))
            {
                throw new DataAccessException(failureMessage, ex);
            }
        }

        private static bool IsDatabaseFailure(Exception exception)
        {
            bool isUpdateFailure = exception is DbUpdateException;
            bool isConnectionFailure = exception is EntityException;

            return isUpdateFailure || isConnectionFailure;
        }

        private static string DescribeInvalidEntities(DbEntityValidationException exception)
        {
            string[] invalidPropertyNames = exception.EntityValidationErrors
                .SelectMany(invalidEntity => invalidEntity.ValidationErrors)
                .Select(validationError => validationError.PropertyName)
                .ToArray();
            string joinedNames = string.Join(PropertySeparator, invalidPropertyNames);

            return string.Format(CultureInfo.InvariantCulture, LogMessages.InvalidEntityFormat, joinedNames);
        }

        private static string BuildConnectionString()
        {
            string connectionString;

            try
            {
                connectionString = ReadConnectionString();
            }
            catch (InvalidOperationException ex)
            {
                string failureMessage = ex.Message;

                throw new DataAccessException(failureMessage, ex);
            }

            return connectionString;
        }

        private static string ReadConnectionString()
        {
            var databaseConnection = new SqlConnectionStringBuilder
            {
                DataSource = EnvironmentVariableReader.Read(ServerVariable),
                InitialCatalog = DatabaseName,
                UserID = EnvironmentVariableReader.Read(UserVariable),
                Password = EnvironmentVariableReader.Read(PasswordVariable),
                MultipleActiveResultSets = true,
                Encrypt = true,
                TrustServerCertificate = true,
                ApplicationName = ApplicationName
            };
            var entityConnection = new EntityConnectionStringBuilder
            {
                Metadata = ModelMetadata,
                Provider = ProviderName,
                ProviderConnectionString = databaseConnection.ConnectionString
            };

            return entityConnection.ConnectionString;
        }
    }
}
