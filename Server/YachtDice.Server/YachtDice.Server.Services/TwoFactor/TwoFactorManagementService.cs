using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.TwoFactor
{
    using Contracts = YachtDice.Server.Contracts.TwoFactor;
    using LogicTwoFactor = YachtDice.Server.Logic.TwoFactor;

    /// <summary>
    /// Shows and turns off the two-step verification and creates the backup codes.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class TwoFactorManagementService : ServiceBase, Contracts.ITwoFactorManagementService
    {
        private readonly LogicTwoFactor.ITwoFactorSettingsService _settingsService;

        /// <summary>
        /// Initializes a new instance of the TwoFactorManagementService class.
        /// </summary>
        /// <param name="settingsService">The service that manages the two-step verification.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public TwoFactorManagementService(
            LogicTwoFactor.ITwoFactorSettingsService settingsService,
            SessionAccess access)
            : base(access)
        {
            _settingsService = settingsService
                ?? throw new ArgumentNullException(nameof(settingsService),
                    LogMessages.TwoFactorManagementNullDependencyMessage);
        }

        /// <summary>
        /// Indicates whether the player has the two-step verification turned on.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>True if the player must enter a code to log in.</returns>
        public bool IsTwoFactorEnabled(string sessionToken)
        {
            bool isEnabled = ExecuteForPlayer(sessionToken, _settingsService.IsEnabled);

            return isEnabled;
        }

        /// <summary>
        /// Turns off the two-step verification after checking the player's password.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the request.</returns>
        public Contracts.TwoFactorChangeResultCode DisableTwoFactor(string sessionToken, string password)
        {
            Contracts.TwoFactorChangeResultCode result =
                ExecuteForPlayer(sessionToken, playerName => ProcessDisable(playerName, password));

            return result;
        }

        /// <summary>
        /// Creates new backup codes after checking the player's password. The codes created before stop working.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the request and the new codes.</returns>
        public Contracts.BackupCodesData CreateBackupCodes(string sessionToken, string password)
        {
            Contracts.BackupCodesData codesData =
                ExecuteForPlayer(sessionToken, playerName => ProcessBackupCodeCreation(playerName, password));

            return codesData;
        }

        /// <summary>
        /// Counts the backup codes that the player has not used.
        /// </summary>
        /// <param name="sessionToken">Token of the session of the player.</param>
        /// <returns>The number of backup codes left.</returns>
        public int CountBackupCodes(string sessionToken)
        {
            int codeCount = ExecuteForPlayer(sessionToken, playerName => _settingsService.CountBackupCodes(playerName));

            return codeCount;
        }

        private Contracts.BackupCodesData ProcessBackupCodeCreation(string displayName, string password)
        {
            LogicTwoFactor.BackupCodeCreation creation = _settingsService.CreateBackupCodes(displayName, password);

            var codesData = new Contracts.BackupCodesData
            {
                Code = Mapping.EnumMapper.Map<
                    LogicTwoFactor.BackupCodeCreationStatus,
                    Contracts.BackupCodesResultCode>(creation.Status),
                Codes = creation.Codes
            };

            return codesData;
        }

        private Contracts.TwoFactorChangeResultCode ProcessDisable(string displayName, string password)
        {
            LogicTwoFactor.TwoFactorChangeStatus logicResult = _settingsService.Disable(displayName, password);

            return Mapping.EnumMapper.Map<LogicTwoFactor.TwoFactorChangeStatus, Contracts.TwoFactorChangeResultCode>(
                logicResult);
        }
    }
}
