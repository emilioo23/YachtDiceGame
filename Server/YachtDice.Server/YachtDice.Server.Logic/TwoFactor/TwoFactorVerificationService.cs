using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Players;

namespace YachtDice.Server.Logic.TwoFactor
{
    /// <summary>
    /// Validates the verification codes and sends them again when the player asks for it. A code with the shape
    /// of a backup code is checked against the backup codes of the player instead of the code sent by email.
    /// </summary>
    public class TwoFactorVerificationService : IVerificationService
    {
        private readonly AppLogger _logger;
        private readonly IPlayerStateRepository _playerRepository;
        private readonly TwoFactorCodeService _codeService;

        /// <summary>
        /// Initializes the service with the components it needs.
        /// </summary>
        /// <param name="playerRepository">Repository used to read players.</param>
        /// <param name="codeService">Service that keeps the verification codes.</param>
        public TwoFactorVerificationService(
            IPlayerStateRepository playerRepository,
            TwoFactorCodeService codeService)
        {
            _playerRepository = playerRepository
                ?? throw new ArgumentNullException(nameof(playerRepository),
                    LogMessages.TwoFactorVerificationNullDependencyMessage);
            _codeService = codeService ?? throw new ArgumentNullException(nameof(codeService),
                LogMessages.TwoFactorVerificationNullDependencyMessage);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Creates a new unique challenge identifier for a login session.
        /// </summary>
        /// <returns>The challenge string.</returns>
        public string CreateChallenge()
        {
            return _codeService.CreateNewChallengeId();
        }

        /// <summary>
        /// Indicates whether verification is locked for the player because of too many failed attempts.
        /// </summary>
        /// <param name="email">The player's email address.</param>
        /// <returns>True if the lockout is still active.</returns>
        public bool IsLocked(string email)
        {
            return _codeService.IsLocked(email);
        }

        /// <summary>
        /// Sends the verification code of a challenge to the email of the player.
        /// </summary>
        /// <param name="player">Player who receives the code.</param>
        /// <param name="challengeId">Challenge that the code answers.</param>
        /// <param name="culture">Language in which the email is written.</param>
        /// <returns>True if the email was sent.</returns>
        public bool SendCode(Player player, string challengeId, CultureInfo culture)
        {
            return _codeService.SendCode(player, challengeId, culture);
        }

        /// <summary>
        /// Indicates whether the player has the two-step verification turned on.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>True if the player must enter a code to log in.</returns>
        public bool HasTwoFactorEnabled(int playerId)
        {
            return _playerRepository.HasTwoFactorEnabled(playerId);
        }

        /// <summary>
        /// Processes the code verification required by the interface.
        /// </summary>
        /// <param name="email">The player's email address.</param>
        /// <param name="verificationCode">The code provided and the session challenge it answers.</param>
        /// <returns>Result status of the verification process.</returns>
        public TwoFactorValidationStatus VerifyPlayerCode(string email, VerificationCode verificationCode)
        {
            TwoFactorValidationStatus status;

            if (TwoFactorCodeService.IsBackupCodeFormat(verificationCode?.Code))
            {
                status = VerifyBackupCode(email, verificationCode);
            }
            else
            {
                status = _codeService.ValidateCode(email, verificationCode);
            }

            LogOutcome(status);

            if (status == TwoFactorValidationStatus.Valid)
            {
                ActivateIfUnverified(email);
            }

            return status;
        }

        /// <summary>
        /// Creates new backup codes for the player. The codes created before stop working.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The new codes, to show them to the player only once.</returns>
        public List<string> CreateBackupCodes(int playerId)
        {
            return _codeService.CreateBackupCodes(playerId);
        }

        /// <summary>
        /// Counts the backup codes that the player has not used.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The number of backup codes left.</returns>
        public int CountBackupCodes(int playerId)
        {
            return _codeService.CountBackupCodes(playerId);
        }

        /// <summary>
        /// Deletes every backup code of the player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        public void RemoveBackupCodes(int playerId)
        {
            _codeService.RemoveBackupCodes(playerId);
        }

        /// <summary>
        /// Processes the code resend required by the interface.
        /// </summary>
        /// <param name="email">The player's email address.</param>
        /// <param name="delivery">The session challenge and the culture name for email localization.</param>
        /// <returns>
        /// Result status of the resend process. The player is not found when the server does not know the challenge,
        /// for example after a restart. A code is only sent when the challenge was issued to that email;
        /// for any other email the answer is the same as for a sent code, so the screen cannot be used to find
        /// out which emails have an account (section 8.8 of the standard).
        /// </returns>
        /// <exception cref="ArgumentNullException">The delivery data is null.</exception>
        public ResendCodeStatus ResendPlayerCode(string email, CodeDelivery delivery)
        {
            if (delivery == null)
            {
                throw new ArgumentNullException(nameof(delivery), LogMessages.NullDeliveryMessage);
            }

            Player player = _playerRepository.FindByEmail(email).FirstOrDefault();
            ResendCodeStatus status = ResendCodeStatus.CodeSent;

            if (string.IsNullOrEmpty(delivery.OwnerName))
            {
                status = ResendCodeStatus.PlayerNotFound;
            }
            else if (IsOwnerOfTheChallenge(player, delivery))
            {
                status = ResendTo(player, delivery);
            }

            return status;
        }

        private void LogOutcome(TwoFactorValidationStatus status)
        {
            if (status == TwoFactorValidationStatus.Valid)
            {
                _logger.Info(LogMessages.AcceptedLogMessage);
            }
            else if (status == TwoFactorValidationStatus.Incorrect)
            {
                _logger.Warning(LogMessages.WrongLogMessage);
            }
            else if (status == TwoFactorValidationStatus.Expired)
            {
                _logger.Warning(LogMessages.TwoFactorVerificationExpiredLogMessage);
            }
            else if (status == TwoFactorValidationStatus.Locked)
            {
                _logger.Warning(LogMessages.TwoFactorVerificationLockedLogMessage);
            }
        }

        private TwoFactorValidationStatus VerifyBackupCode(string email, VerificationCode verificationCode)
        {
            Player player = _playerRepository.FindByEmail(email).FirstOrDefault();
            TwoFactorValidationStatus status;

            if (player == null)
            {
                status = _codeService.ValidateCode(email, verificationCode);
            }
            else
            {
                status = _codeService.ValidateBackupCode(email, player.Id, verificationCode);
            }

            return status;
        }

        private void ActivateIfUnverified(string email)
        {
            Player player = _playerRepository.FindByEmail(email).FirstOrDefault();

            if (player != null && player.State == PlayerState.Unverified.ToString())
            {
                _playerRepository.SaveState(player.Id, PlayerState.Active.ToString());
            }
        }

        private static bool IsOwnerOfTheChallenge(Player player, CodeDelivery delivery)
        {
            return string.Equals(player?.DisplayName, delivery.OwnerName, StringComparison.Ordinal);
        }

        private ResendCodeStatus ResendTo(Player player, CodeDelivery delivery)
        {
            ResendCodeStatus status;

            if (_codeService.IsLocked(player.Email))
            {
                status = ResendCodeStatus.VerificationLocked;
            }
            else if (!_codeService.IsResendAllowed(player.Email, delivery.ChallengeId))
            {
                status = ResendCodeStatus.ResendTooSoon;
            }
            else
            {
                var culture = new CultureInfo(delivery.CultureName);
                bool isSent = _codeService.SendCode(player, delivery.ChallengeId, culture);
                status = isSent ? ResendCodeStatus.CodeSent : ResendCodeStatus.CodeSendFailed;
            }

            return status;
        }
    }
}