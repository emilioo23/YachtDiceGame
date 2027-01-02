using System;
using System.Globalization;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Moderation;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Logic.Security;
using YachtDice.Server.Logic.TwoFactor;

namespace YachtDice.Server.Logic.Authentication
{
    /// <summary>
    /// Validates and registers new players synchronously.
    /// </summary>
    public class RegistrationService : IRegistrationService
    {
        private const int DefaultAvatarId = 1;
        private const int HoursToVerifyEmail = 48;
        private const int InitialExperience = 0;
        private const int EmptyLength = 0;

        private readonly AppLogger _logger;
        private readonly IPlayerRegistrationRepository _playerRepository;
        private readonly OffensiveWordFilter _wordFilter;
        private readonly TwoFactorCodeService _codeService;

        /// <summary>
        /// Initializes the service with the data access, the filter of offensive words and the sender of codes
        /// that it needs.
        /// </summary>
        /// <param name="playerRepository">Repository used to read and save players.</param>
        /// <param name="wordFilter">Filter that rejects the usernames with offensive words.</param>
        /// <param name="codeService">Service that creates and sends the verification codes.</param>
        public RegistrationService(
            IPlayerRegistrationRepository playerRepository,
            OffensiveWordFilter wordFilter,
            TwoFactorCodeService codeService)
        {
            _playerRepository = playerRepository
                ?? throw new ArgumentNullException(nameof(playerRepository),
                    LogMessages.RegistrationNullRepositoryMessage);
            _wordFilter = wordFilter ?? throw new ArgumentNullException(nameof(wordFilter),
                LogMessages.NullWordFilterMessage);
            _codeService = codeService ?? throw new ArgumentNullException(nameof(codeService),
                LogMessages.RegistrationNullCodeServiceMessage);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Validates the data and registers the player if everything is correct.
        /// </summary>
        /// <param name="newPlayer">Data of the new player.</param>
        /// <param name="plainPassword">The player's plain text password.</param>
        /// <returns>Result of the registration attempt.</returns>
        public RegistrationResult RegisterPlayer(Player newPlayer, string plainPassword)
        {
            if (newPlayer == null)
            {
                throw new ArgumentNullException(nameof(newPlayer), LogMessages.RegistrationNullPlayerMessage);
            }

            RegistrationResult result = FindRegistrationProblem(newPlayer, plainPassword);

            if (result == RegistrationResult.Success)
            {
                result = SavePlayer(newPlayer, plainPassword);
            }

            if (result == RegistrationResult.Success)
            {
                _logger.Info(LogMessages.RegisteredLogMessage);
            }

            return result;
        }

        /// <summary>
        /// Sends the verification code to the email of a player who has just registered.
        /// </summary>
        /// <param name="player">The player that was registered.</param>
        /// <param name="culture">Language in which the email is written.</param>
        /// <returns>The challenge that the code answers and whether the email was delivered.</returns>
        /// <exception cref="ArgumentNullException">The player or the culture is null.</exception>
        public RegistrationVerification SendVerificationCode(Player player, CultureInfo culture)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player), LogMessages.RegistrationNullPlayerMessage);
            }

            string challengeId = _codeService.CreateNewChallengeId();
            bool isSent = _codeService.SendCode(player, challengeId, culture);

            if (isSent)
            {
                _logger.Info(string.Format(CultureInfo.InvariantCulture, LogMessages.CodeSentLogFormat, player.Id));
            }

            return new RegistrationVerification(challengeId, isSent);
        }

        /// <summary>
        /// Deletes the accounts that did not confirm the email in the 48 hours after they were registered, so
        /// the email can be used again.
        /// </summary>
        /// <param name="now">Current moment.</param>
        /// <returns>How many accounts were deleted.</returns>
        /// <exception cref="DataAccessException">The accounts could not be deleted.</exception>
        public int RemoveUnverifiedAccounts(DateTime now)
        {
            DateTime registeredBefore = now.AddHours(-HoursToVerifyEmail);

            return _playerRepository.RemoveUnverifiedAccounts(PlayerState.Unverified.ToString(), registeredBefore);
        }

        private RegistrationResult FindRegistrationProblem(Player player, string plainPassword)
        {
            RegistrationResult result = RegistrationResult.Success;

            if (!HasRequiredFields(player, plainPassword))
            {
                result = RegistrationResult.MissingRequiredField;
            }
            else if (!HasValidLengths(player))
            {
                result = RegistrationResult.FieldTooLong;
            }
            else if (!CredentialRules.IsValidUsername(player.Username.Trim()))
            {
                result = RegistrationResult.InvalidUsername;
            }
            else if (_wordFilter.ContainsOffensiveWord(player.Username.Trim()))
            {
                result = RegistrationResult.OffensiveUsername;
            }
            else if (!HasValidNames(player))
            {
                result = RegistrationResult.InvalidName;
            }
            else if (!CredentialRules.IsValid(player.Email.Trim()))
            {
                result = RegistrationResult.InvalidEmail;
            }
            else if (!CredentialRules.IsStrongPassword(plainPassword))
            {
                result = RegistrationResult.WeakPassword;
            }

            return result;
        }

        private static bool HasRequiredFields(Player player, string plainPassword)
        {
            bool hasNames = !string.IsNullOrWhiteSpace(player.FirstName) && !string.IsNullOrWhiteSpace(player.LastName);
            bool hasCredentials = !string.IsNullOrWhiteSpace(player.Username)
                && !string.IsNullOrWhiteSpace(plainPassword);
            bool hasEmail = !string.IsNullOrWhiteSpace(player.Email);

            return hasNames && hasCredentials && hasEmail;
        }

        private static bool HasValidNames(Player player)
        {
            return CredentialRules.IsValidPersonName(player.FirstName.Trim())
                && CredentialRules.IsValidPersonName(player.LastName.Trim());
        }

        private static bool HasValidLengths(Player player)
        {
            int usernameLength = GetTrimmedLength(player.Username);
            int emailLength = GetTrimmedLength(player.Email);
            int firstNameLength = GetTrimmedLength(player.FirstName);
            int lastNameLength = GetTrimmedLength(player.LastName);

            bool hasValidNameLengths = firstNameLength <= CredentialRules.NameMaxLength
                && lastNameLength <= CredentialRules.NameMaxLength;
            bool hasValidUsernameLength = usernameLength <= CredentialRules.UsernameMaxLength;
            bool hasValidEmailLength = emailLength <= CredentialRules.EmailMaxLength;

            return hasValidNameLengths && hasValidUsernameLength && hasValidEmailLength;
        }

        private static int GetTrimmedLength(string text)
        {
            return text?.Trim().Length ?? EmptyLength;
        }

        private RegistrationResult SavePlayer(Player player, string plainPassword)
        {
            RegistrationResult result = FindDuplicate(player);

            if (result == RegistrationResult.Success)
            {
                PreparePlayerEntity(player, plainPassword);
                result = AddPlayer(player);
            }

            return result;
        }

        private RegistrationResult FindDuplicate(Player player)
        {
            RegistrationResult result = RegistrationResult.Success;

            if (_playerRepository.EmailExists(player.Email.Trim()))
            {
                result = RegistrationResult.EmailAlreadyRegistered;
            }
            else if (_playerRepository.UsernameExists(player.Username.Trim()))
            {
                result = RegistrationResult.UsernameAlreadyTaken;
            }

            return result;
        }

        private RegistrationResult AddPlayer(Player player)
        {
            RegistrationResult result = RegistrationResult.Success;

            try
            {
                _playerRepository.Add(player);
            }
            catch (DataAccessException ex)
            {
                result = FindDuplicate(player);

                if (result == RegistrationResult.Success)
                {
                    throw;
                }

                _logger.Warning(ex, LogMessages.RegistrationDuplicateOnSaveLogMessage);
            }

            return result;
        }

        private static void PreparePlayerEntity(Player player, string plainPassword)
        {
            player.AvatarId = DefaultAvatarId;
            player.Username = player.Username.Trim();
            player.Email = player.Email.Trim();
            player.PwdHash = PasswordHasher.ComputeHash(plainPassword);
            player.State = PlayerState.Unverified.ToString();
            player.RegistrationDate = DateTime.UtcNow;
            player.XP = InitialExperience;
            player.DisplayName = player.Username;
            player.FirstName = player.FirstName.Trim();
            player.LastName = player.LastName.Trim();
        }
    }
}