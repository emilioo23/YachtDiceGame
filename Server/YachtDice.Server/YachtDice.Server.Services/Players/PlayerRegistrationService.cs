using System;
using System.Globalization;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Players
{
    using Contracts = YachtDice.Server.Contracts.Players;
    using Data = YachtDice.Server.Data;
    using LogicAuth = YachtDice.Server.Logic.Authentication;
    using LogicGame = YachtDice.Server.Logic.Game;

    /// <summary>
    /// Implements the player registration service contract for the server.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class PlayerRegistrationService : ServiceBase, Contracts.IPlayerRegistrationService
    {
        private const int CleanupIntervalSeconds = 3600;

        private readonly LogicAuth.IRegistrationService _registrationLogic;
        private LogicGame.TurnClock _cleanupClock;

        /// <summary>
        /// Initializes a new instance of the PlayerRegistrationService class.
        /// </summary>
        /// <param name="registrationLogic">The registration logic service.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        public PlayerRegistrationService(LogicAuth.IRegistrationService registrationLogic, SessionAccess access)
            : base(access)
        {
            _registrationLogic = registrationLogic
                ?? throw new ArgumentNullException(nameof(registrationLogic),
                    LogMessages.PlayerRegistrationNullDependencyMessage);
            _cleanupClock = StartCleanupClock();
        }

        /// <summary>
        /// Registers a new player and sends the verification code to the email.
        /// </summary>
        /// <param name="newPlayer">Data of the player who wants to register.</param>
        /// <returns>A code indicating the result of the registration attempt and the challenge of the code.</returns>
        public Contracts.RegistrationData RegisterPlayer(Contracts.Player newPlayer)
        {
            Contracts.RegistrationData result = Execute(newPlayer, () => ProcessRegistration(newPlayer));

            return result;
        }

        private LogicGame.TurnClock StartCleanupClock()
        {
            return new LogicGame.TurnClock(
                LogicGame.TurnClock.NoTurnNumber,
                CleanupIntervalSeconds,
                RemoveUnverifiedAccounts);
        }

        private void RemoveUnverifiedAccounts()
        {
            try
            {
                int removedCount = _registrationLogic.RemoveUnverifiedAccounts(DateTime.UtcNow);

                if (removedCount > 0)
                {
                    LogInfo(LogMessages.RemovedAccountsLogMessage);
                }
            }
            finally
            {
                _cleanupClock.Dispose();
                _cleanupClock = StartCleanupClock();
            }
        }

        private Contracts.RegistrationData ProcessRegistration(Contracts.Player newPlayer)
        {
            Data.Player logicPlayer = Mapping.RegistrationMapper.ToEntity(newPlayer);
            LogicAuth.RegistrationResult logicResult =
                _registrationLogic.RegisterPlayer(logicPlayer, newPlayer.Password);
            Contracts.RegistrationData registrationData;

            if (logicResult == LogicAuth.RegistrationResult.Success)
            {
                registrationData = StartVerification(logicPlayer, newPlayer.CultureName);
            }
            else
            {
                registrationData = Mapping.RegistrationMapper.ToContract(logicResult);
            }

            return registrationData;
        }

        private Contracts.RegistrationData StartVerification(Data.Player player, string cultureName)
        {
            CultureInfo culture = Mapping.CultureParser.Parse(cultureName);
            LogicAuth.RegistrationVerification verification = _registrationLogic.SendVerificationCode(player, culture);

            Sessions.StartPending(player.DisplayName, verification.ChallengeId);

            return Mapping.RegistrationMapper.ToContract(verification);
        }
    }
}
