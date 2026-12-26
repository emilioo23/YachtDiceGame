using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using LogicPlayers = YachtDice.Server.Logic.Players;

    /// <summary>
    /// Changes the username of an account or deletes it, and keeps the sessions of the player up to date.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class AccountService : ServiceBase, Contracts.IAccountService
    {
        private readonly LogicPlayers.ProfileService _profileService;

        /// <summary>
        /// Initializes a new instance of the AccountService class.
        /// </summary>
        /// <param name="profileService">Logic that builds and changes the profile of the players.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public AccountService(LogicPlayers.ProfileService profileService, SessionAccess access)
            : base(access)
        {
            _profileService = profileService
                ?? throw new ArgumentNullException(nameof(profileService), LogMessages.AccountNullDependencyMessage);
        }

        /// <inheritdoc />
        public Contracts.UsernameChangeResultCode ChangeUsername(string sessionToken, string newUsername)
        {
            Contracts.UsernameChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessUsernameChange(playerName, newUsername));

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
                ExecuteForPlayer(sessionToken, playerName => ProcessAccountDeletion(playerName, password));

            return result;
        }

        private Contracts.UsernameChangeResultCode ProcessUsernameChange(string currentName, string newUsername)
        {
            LogicPlayers.UsernameChangeStatus status = _profileService.ChangeUsername(currentName, newUsername);

            if (status == LogicPlayers.UsernameChangeStatus.Success)
            {
                Sessions.Rename(currentName, newUsername.Trim());
            }

            return Mapping.EnumMapper
                .Map<LogicPlayers.UsernameChangeStatus, Contracts.UsernameChangeResultCode>(status);
        }

        private Contracts.AccountDeletionResultCode ProcessAccountDeletion(string playerName, string password)
        {
            LogicPlayers.AccountDeletionStatus status = _profileService.DeleteAccount(playerName, password);

            if (status == LogicPlayers.AccountDeletionStatus.Success)
            {
                Sessions.EndFor(playerName);
            }

            return Mapping.EnumMapper.Map<LogicPlayers.AccountDeletionStatus, Contracts.AccountDeletionResultCode>(
                status);
        }
    }
}
