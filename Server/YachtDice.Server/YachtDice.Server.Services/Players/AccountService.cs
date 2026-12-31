using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Players
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using LogicPlayers = YachtDice.Server.Logic.Players;

    /// <summary>
    /// Changes the username of an account or deletes it, and keeps the sessions of the player up to date.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class AccountService : ServiceBase, Contracts.IAccountService
    {
        private readonly LogicPlayers.IPlayerAccountService _accountService;

        /// <summary>
        /// Initializes a new instance of the AccountService class.
        /// </summary>
        /// <param name="accountService">Logic that changes the username of a player or deletes the account.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public AccountService(LogicPlayers.IPlayerAccountService accountService, SessionAccess access)
            : base(access)
        {
            _accountService = accountService
                ?? throw new ArgumentNullException(nameof(accountService), LogMessages.AccountNullDependencyMessage);
        }

        /// <summary>
        /// Changes the username of a player after checking that the new one is valid and free.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="newUsername">Username that the player wants.</param>
        /// <returns>The result of the change.</returns>
        public Contracts.UsernameChangeResultCode ChangeUsername(string sessionToken, string newUsername)
        {
            Contracts.UsernameChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => SaveUsername(playerName, newUsername));

            return result;
        }

        /// <summary>
        /// Deletes the account of a player with all its data.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Password that the player typed to confirm the deletion.</param>
        /// <returns>The result of the deletion.</returns>
        public Contracts.AccountDeletionResultCode DeleteAccount(string sessionToken, string password)
        {
            Contracts.AccountDeletionResultCode result =
                ExecuteForPlayer(sessionToken, playerName => RemoveAccount(playerName, password));

            return result;
        }

        private Contracts.UsernameChangeResultCode SaveUsername(string currentName, string newUsername)
        {
            LogicPlayers.UsernameChangeStatus status = _accountService.ChangeUsername(currentName, newUsername);

            if (status == LogicPlayers.UsernameChangeStatus.Success)
            {
                Sessions.RenamePlayer(currentName, newUsername.Trim());
            }

            return Mapping.EnumMapper
                .Map<LogicPlayers.UsernameChangeStatus, Contracts.UsernameChangeResultCode>(status);
        }

        private Contracts.AccountDeletionResultCode RemoveAccount(string playerName, string password)
        {
            LogicPlayers.AccountDeletionStatus status = _accountService.DeleteAccount(playerName, password);

            if (status == LogicPlayers.AccountDeletionStatus.Success)
            {
                Sessions.EndSessions(playerName);
            }

            return Mapping.EnumMapper.Map<LogicPlayers.AccountDeletionStatus, Contracts.AccountDeletionResultCode>(
                status);
        }
    }
}
