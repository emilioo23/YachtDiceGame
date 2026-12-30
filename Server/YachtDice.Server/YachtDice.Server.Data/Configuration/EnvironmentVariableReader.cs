using System;
using System.Globalization;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Data.Configuration
{
    /// <summary>
    /// Reads the settings of the server that are kept outside the code, such as the users and the passwords.
    /// </summary>
    public static class EnvironmentVariableReader
    {
        /// <summary>
        /// Reads an environment variable that the server needs.
        /// </summary>
        /// <param name="variableName">Name of the variable.</param>
        /// <returns>The value of the variable.</returns>
        /// <exception cref="InvalidOperationException">The variable is not defined on this computer.</exception>
        public static string Read(string variableName)
        {
            string variableValue = Environment.GetEnvironmentVariable(variableName);

            if (string.IsNullOrWhiteSpace(variableValue))
            {
                string message = string.Format(
                    CultureInfo.InvariantCulture,
                    LogMessages.MissingVariableFormat,
                    variableName);

                throw new InvalidOperationException(message);
            }

            return variableValue;
        }
    }
}
