namespace YachtDice.Server.Services.Mapping
{
    using Contracts = YachtDice.Server.Contracts.Authentication;
    using LogicAuth = YachtDice.Server.Logic.Authentication;

    /// <summary>
    /// Converts the data of a login of the client into the logic layer and its result into the data contract.
    /// </summary>
    internal static class LoginMapper
    {
        /// <summary>
        /// Reads the credentials that a player wrote.
        /// </summary>
        /// <param name="credentials">Credentials sent by the client.</param>
        /// <returns>The credentials for the logic layer.</returns>
        public static LogicAuth.LoginCredentials ToLogic(Contracts.LoginCredentials credentials)
        {
            var logicCredentials = new LogicAuth.LoginCredentials
            {
                Identifier = credentials.Identifier,
                Password = credentials.Password,
                Culture = CultureParser.Parse(credentials.CultureName)
            };

            return logicCredentials;
        }

        /// <summary>
        /// Creates the data contract of a login, with a password or with a passkey.
        /// </summary>
        /// <param name="loginResult">Result of the logic layer.</param>
        /// <param name="sessionToken">Token of the session of the player; empty if the login failed.</param>
        /// <returns>The login data for the client.</returns>
        public static Contracts.LoginData ToContract(LogicAuth.LoginResult loginResult, string sessionToken)
        {
            var loginData = new Contracts.LoginData
            {
                Code = EnumMapper.Map<LogicAuth.LoginStatus, Contracts.LoginResultCode>(loginResult.Status),
                DisplayName = loginResult.DisplayName,
                FirstName = loginResult.FirstName,
                Email = loginResult.Email,
                ChallengeId = loginResult.ChallengeId,
                SessionToken = sessionToken
            };

            return loginData;
        }
    }
}