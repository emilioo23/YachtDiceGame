using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Email;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Security;

namespace YachtDice.Server.Logic.Authentication
{
    /// <summary>
    /// Recovers and changes the passwords of the accounts.
    /// </summary>
    public class PasswordService : IPasswordRecoveryService, IPasswordChangeService
    {
        private const int RecentLockDays = 7;

        private readonly AppLogger _logger;
        private readonly IPasswordResetRepository _resetRepository;
        private readonly CodeEmailSender _emailSender;
        private readonly PasswordResetAttemptCounter _attempts = new PasswordResetAttemptCounter();
        private readonly LoginAttemptTracker _attemptTracker;

        /// <summary>
        /// Initializes the service with the components it needs.
        /// </summary>
        /// <param name="resetRepository">Repository that keeps the recovery codes and finds the players.</param>
        /// <param name="emailSender">Sender of the email with the recovery code and its template.</param>
        /// <param name="attemptTracker">Counter of wrong passwords, shared by all the logins of the server.</param>
        public PasswordService(
            IPasswordResetRepository resetRepository,
            CodeEmailSender emailSender,
            LoginAttemptTracker attemptTracker)
        {
            _resetRepository = resetRepository
                ?? throw new ArgumentNullException(nameof(resetRepository), LogMessages.PasswordNullDependencyMessage);
            _emailSender = emailSender
                ?? throw new ArgumentNullException(nameof(emailSender), LogMessages.PasswordNullDependencyMessage);
            _attemptTracker = attemptTracker
                ?? throw new ArgumentNullException(nameof(attemptTracker), LogMessages.PasswordNullDependencyMessage);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Generates a recovery code and sends it to the email of the account.
        /// </summary>
        /// <param name="email">Email of the account to recover.</param>
        /// <param name="culture">Language in which the email is written.</param>
        /// <returns>Outcome of the request.</returns>
        public PasswordResetRequestStatus RequestReset(string email, CultureInfo culture)
        {
            if (culture == null)
            {
                throw new ArgumentNullException(nameof(culture), LogMessages.NullArgumentMessage);
            }

            PasswordResetRequestStatus status = PasswordResetRequestStatus.MissingRequiredField;

            if (!string.IsNullOrWhiteSpace(email))
            {
                Player player = _resetRepository.FindByEmail(email.Trim()).FirstOrDefault();
                status = PasswordResetRequestStatus.CodeSent;

                if (player != null && !WasCodeSentRecently(player.Id))
                {
                    _logger.Info(LogMessages.RequestedLogMessage);
                    CreateAndSendCode(player, culture);
                }
            }

            return status;
        }

        /// <summary>
        /// Checks the recovery code and, if it is correct, saves the new password.
        /// </summary>
        /// <param name="email">Email of the account to recover.</param>
        /// <param name="resetCode">Recovery code written by the player.</param>
        /// <param name="newPassword">Password that the player wants.</param>
        /// <returns>Outcome of the confirmation.</returns>
        public PasswordResetStatus ConfirmReset(string email, string resetCode, string newPassword)
        {
            PasswordResetStatus status;

            if (!HasAllFields(email, resetCode, newPassword))
            {
                status = PasswordResetStatus.MissingRequiredField;
            }
            else if (!CredentialRules.IsStrongPassword(newPassword))
            {
                status = PasswordResetStatus.WeakPassword;
            }
            else
            {
                status = CheckPlayerCode(email, resetCode, newPassword);
            }

            return status;
        }

        /// <summary>
        /// Changes the password of a player after checking the current one.
        /// </summary>
        /// <param name="displayName">Name of the player who is logged in.</param>
        /// <param name="currentPassword">Password that the player uses now.</param>
        /// <param name="newPassword">Password that the player wants.</param>
        /// <returns>The result of the change.</returns>
        /// <exception cref="Data.Exceptions.DataAccessException">The password could not be read or saved.</exception>
        public PasswordChangeStatus ChangePassword(string displayName, string currentPassword, string newPassword)
        {
            Player player = FindPlayer(displayName);
            PasswordChangeStatus status = PasswordChangeStatus.PlayerNotFound;

            if (player != null)
            {
                status = CheckAndChange(player, currentPassword, newPassword);
            }

            return status;
        }

        /// <summary>
        /// Gets the last change of password of the player and the last lock of the account, if it was recent.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The summary; it says that nothing happened if the player does not exist.</returns>
        public SecuritySummary GetSecuritySummary(string displayName)
        {
            Player player = FindPlayer(displayName);
            var summary = new SecuritySummary { LockReason = string.Empty };

            if (player != null)
            {
                List<DateTime> changeDates = _resetRepository.FindPasswordChangeDates(player.Id);
                AccountLock lastLock = _attemptTracker.FindLocks(player.Id).FirstOrDefault();

                summary.HasPasswordChange = changeDates.Any();
                summary.LastPasswordChange = changeDates.FirstOrDefault();
                AddLock(summary, lastLock);
            }

            return summary;
        }

        private static bool HasAllFields(string email, string resetCode, string newPassword)
        {
            bool hasEmail = !string.IsNullOrWhiteSpace(email);
            bool hasResetCode = !string.IsNullOrWhiteSpace(resetCode);
            bool hasNewPassword = !string.IsNullOrWhiteSpace(newPassword);

            return hasEmail && hasResetCode && hasNewPassword;
        }

        private bool WasCodeSentRecently(int playerId)
        {
            PwdResetToken token = _resetRepository.FindByPlayerId(playerId).FirstOrDefault();
            var isRecent = false;

            if (token != null)
            {
                DateTime createdAt = token.ExpireDate.AddMinutes(-SecureCodes.ExpirationMinutes);
                isRecent = DateTime.UtcNow < createdAt.AddSeconds(SecureCodes.ResendCooldownSeconds);
            }

            return isRecent;
        }

        private void CreateAndSendCode(Player player, CultureInfo culture)
        {
            string resetCode = SecureCodes.Generate(SecureCodes.CodeLength);
            string codeHash = PasswordHasher.ComputeResetCodeHash(player.Id, resetCode);

            var token = new PwdResetToken
            {
                PlayerId = player.Id,
                Token = codeHash,
                ExpireDate = DateTime.UtcNow.AddMinutes(SecureCodes.ExpirationMinutes)
            };

            _resetRepository.Save(token);
            _attempts.Reset(player.Id);

            bool isSent = _emailSender.Send(player, resetCode, culture);

            if (!isSent)
            {
                _resetRepository.Delete(player.Id);
            }

        }

        private PasswordResetStatus CheckPlayerCode(string email, string resetCode, string newPassword)
        {
            Player player = _resetRepository.FindByEmail(email.Trim()).FirstOrDefault();
            PasswordResetStatus status = PasswordResetStatus.CodeExpired;

            if (player != null)
            {
                status = CheckSavedCode(player, resetCode, newPassword);
            }

            return status;
        }

        private PasswordResetStatus CheckSavedCode(Player player, string resetCode, string newPassword)
        {
            PwdResetToken token = _resetRepository.FindByPlayerId(player.Id).FirstOrDefault();
            PasswordResetStatus status = PasswordResetStatus.CodeExpired;

            if (token != null && token.ExpireDate < DateTime.UtcNow)
            {
                _resetRepository.Delete(player.Id);
            }
            else if (token != null)
            {
                status = CheckCodeMatch(token, resetCode, newPassword);
            }

            return status;
        }

        private PasswordResetStatus CheckCodeMatch(PwdResetToken token, string resetCode, string newPassword)
        {
            int playerId = token.PlayerId;
            string enteredHash = PasswordHasher.ComputeResetCodeHash(playerId, resetCode.Trim());
            bool isCorrect = string.Equals(enteredHash, token.Token, StringComparison.OrdinalIgnoreCase);
            PasswordResetStatus status;

            if (isCorrect)
            {
                status = SaveRecoveredPassword(playerId, newPassword);
            }
            else
            {
                status = RegisterWrongCode(playerId);
            }

            return status;
        }

        private PasswordResetStatus SaveRecoveredPassword(int playerId, string newPassword)
        {
            Func<string, bool> isSamePassword = passwordHash => PasswordHasher.Verify(newPassword, passwordHash);
            bool isUsedBefore = _resetRepository.FindRecentPasswordHashes(playerId).Any(isSamePassword);
            PasswordResetStatus status = PasswordResetStatus.PasswordUsedBefore;

            if (!isUsedBefore)
            {
                _resetRepository.CompleteReset(playerId, PasswordHasher.ComputeHash(newPassword));
                _attempts.Reset(playerId);
                _logger.Info(LogMessages.ChangedLogMessage);
                status = PasswordResetStatus.PasswordChanged;
            }

            return status;
        }

        private PasswordResetStatus RegisterWrongCode(int playerId)
        {
            PasswordResetStatus status = PasswordResetStatus.IncorrectCode;

            if (_attempts.RegisterFailure(playerId) >= SecureCodes.MaxFailedAttempts)
            {
                _resetRepository.Delete(playerId);
                _attempts.Reset(playerId);
                _logger.Info(LogMessages.TooManyAttemptsLogMessage);
                status = PasswordResetStatus.TooManyAttempts;
            }

            return status;
        }

        private PasswordChangeStatus CheckAndChange(Player player, string currentPassword, string newPassword)
        {
            PasswordChangeStatus status = FindProblem(player, currentPassword, newPassword);

            if (status == PasswordChangeStatus.Success)
            {
                _resetRepository.CompleteReset(player.Id, PasswordHasher.ComputeHash(newPassword));
                _attemptTracker.RegisterSuccess(player.Id);
                _logger.Info(LogMessages.ChangedFromSettingsLogMessage);
            }

            return status;
        }

        private PasswordChangeStatus FindProblem(Player player, string currentPassword, string newPassword)
        {
            PasswordChangeStatus status = PasswordChangeStatus.Success;

            if (_attemptTracker.GetLock(player.Id, DateTime.UtcNow) != LoginLock.None)
            {
                status = PasswordChangeStatus.TooManyAttempts;
            }
            else if (!IsCurrentPassword(player, currentPassword))
            {
                _attemptTracker.RegisterFailure(player.Id, DateTime.UtcNow);
                _logger.Info(LogMessages.PasswordWrongPasswordLogMessage);
                status = PasswordChangeStatus.WrongCurrentPassword;
            }
            else if (!CredentialRules.IsStrongPassword(newPassword))
            {
                status = PasswordChangeStatus.InvalidNewPassword;
            }
            else if (IsUsedBefore(player.Id, newPassword))
            {
                status = PasswordChangeStatus.PasswordUsedBefore;
            }

            return status;
        }

        private static bool IsCurrentPassword(Player player, string password)
        {
            bool hasValidSize = !string.IsNullOrEmpty(password) && password.Length <= CredentialRules.PasswordMaxLength;

            return hasValidSize && PasswordHasher.Verify(password, player.PwdHash);
        }

        private bool IsUsedBefore(int playerId, string newPassword)
        {
            Func<string, bool> isSamePassword = passwordHash => PasswordHasher.Verify(newPassword, passwordHash);

            return _resetRepository.FindRecentPasswordHashes(playerId).Any(isSamePassword);
        }

        private static void AddLock(SecuritySummary summary, AccountLock lastLock)
        {
            DateTime recentLimit = DateTime.UtcNow.AddDays(-RecentLockDays);

            if (lastLock != null && lastLock.LockedUntil >= recentLimit)
            {
                summary.HasRecentLock = true;
                summary.LockedUntil = lastLock.LockedUntil;
                summary.LockReason = lastLock.LockType;
            }
        }

        private Player FindPlayer(string displayName)
        {
            var matches = new List<Player>();

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                matches = _resetRepository.FindByName(displayName);
            }

            return matches.FirstOrDefault();
        }
    }
}
