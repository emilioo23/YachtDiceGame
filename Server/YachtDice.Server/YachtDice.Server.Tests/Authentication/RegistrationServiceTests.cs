using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Logic.Moderation;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Logic.Security;
using YachtDice.Server.Logic.TwoFactor;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Authentication
{
    /// <summary>
    /// Basic rules of the registration of a new player.
    /// </summary>
    public class RegistrationServiceTests
    {
        private const string Username = "gabrielhernandez";
        private const string OtherUsername = "emilio23";
        private const string Email = "gabriel@example.com";
        private const string OtherEmail = "emilio@example.com";
        private const string InvalidEmail = "not-an-email";
        private const string Password = "Secret123!";
        private const string FirstName = "Gabriel";
        private const string LastName = "Hernandez";
        private const string WhitespaceOnly = "   ";
        private const string UsernameWithSpaces = "gabriel hm";
        private const string WeakPassword = "abc";
        private const string OffensiveWord = "pendejo";
        private const string OffensiveUsername = "el_pendejo99";
        private const string EmailDomain = "@example.com";
        private const char FillCharacter = 'a';
        private const int UsernameMaxLength = 20;
        private const int EmailMaxLength = 100;
        private const int NameMaxLength = 50;
        private const int FiftyHours = 50;
        private const int TenHours = 10;
        private const int OneAccount = 1;
        private const string LastNameWithNumber = "Hernandez3";
        private const string FirstNameWithAccent = "Jos\u00E9 Mar\u00EDa";
        private const string LastNameWithAccent = "O'Brien-N\u00FA\u00F1ez";
        private const string FirstNameWithNumber = "Gabriel2";
        private const string CultureName = "es-MX";
        private const string CodePattern = @"\b\d{6}\b";
        private const int CodeRegexTimeoutMilliseconds = 100;

        private static readonly CultureInfo _culture = new CultureInfo(CultureName);
        private static readonly Regex _codeRegex = new Regex(
            CodePattern,
            RegexOptions.None,
            TimeSpan.FromMilliseconds(CodeRegexTimeoutMilliseconds));
        private static readonly string _usernameAtTheLimit = new string(FillCharacter, UsernameMaxLength);
        private static readonly string _tooLongUsername = new string(FillCharacter, UsernameMaxLength + 1);
        private static readonly string _tooLongName = new string(FillCharacter, NameMaxLength + 1);
        private static readonly string _tooLongEmail =
            new string(FillCharacter, EmailMaxLength - EmailDomain.Length + 1) + EmailDomain;

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly InMemoryEmailService _emailService = new InMemoryEmailService();
        private readonly TwoFactorCodeService _codeService;
        private readonly RegistrationService _service;

        /// <summary>
        /// Prepares the service with an empty list of players and without sending real emails.
        /// </summary>
        public RegistrationServiceTests()
        {
            _codeService = new TwoFactorCodeService(
                new InMemoryBackupCodeRepository(),
                InMemoryEmailSenders.CreateTwoFactor(_emailService));
            _service = CreateService(_codeService);
        }

        [Fact]
        public void RegisterPlayer_ValidData_ReturnsSuccess()
        {
            Player newPlayer = CreatePlayer(Username, Email);

            RegistrationResult registrationResult = _service.RegisterPlayer(newPlayer, Password);

            Assert.Equal(RegistrationResult.Success, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_ValidData_SavesTheAccountAsUnverified()
        {
            _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            Assert.Equal(PlayerState.Unverified.ToString(), _players.Players.Single().State);
        }

        [Fact]
        public void RemoveUnverifiedAccounts_UnverifiedForFiftyHours_DeletesTheAccount()
        {
            _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            int removedCountResult = _service.RemoveUnverifiedAccounts(DateTime.UtcNow.AddHours(FiftyHours));

            Assert.Equal(OneAccount, removedCountResult);
        }

        [Fact]
        public void RemoveUnverifiedAccounts_UnverifiedForTenHours_KeepsTheAccount()
        {
            _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            _service.RemoveUnverifiedAccounts(DateTime.UtcNow.AddHours(TenHours));

            Assert.Single(_players.Players);
        }

        [Fact]
        public void RemoveUnverifiedAccounts_VerifiedOldAccount_KeepsTheAccount()
        {
            _service.RegisterPlayer(CreatePlayer(Username, Email), Password);
            _players.Players.Single().State = PlayerState.Active.ToString();

            _service.RemoveUnverifiedAccounts(DateTime.UtcNow.AddHours(FiftyHours));

            Assert.Single(_players.Players);
        }

        [Fact]
        public void RegisterPlayer_ValidData_SavesThePlayerWithTheHashedPassword()
        {
            Player newPlayer = CreatePlayer(Username, Email);
            var savedPasswordExpected = new { IsPlainText = false, MatchesThePassword = true };

            _service.RegisterPlayer(newPlayer, Password);

            Player savedPlayer = _players.Players.Single();
            var savedPasswordResult = new
            {
                IsPlainText = savedPlayer.PwdHash == Password,
                MatchesThePassword = PasswordHasher.Verify(Password, savedPlayer.PwdHash)
            };
            Assert.Equal(savedPasswordExpected, savedPasswordResult);
        }

        [Fact]
        public void RegisterPlayer_EmailAlreadyRegistered_ReturnsEmailAlreadyRegistered()
        {
            _players.Add(CreatePlayer(OtherUsername, Email));

            RegistrationResult registrationResult = _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            Assert.Equal(RegistrationResult.EmailAlreadyRegistered, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_EmailAlreadyRegistered_KeepsOnlyTheFirstPlayer()
        {
            _players.Add(CreatePlayer(OtherUsername, Email));

            _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            Assert.Single(_players.Players);
        }

        [Fact]
        public void RegisterPlayer_UsernameAlreadyTaken_ReturnsUsernameAlreadyTaken()
        {
            _players.Add(CreatePlayer(Username, OtherEmail));

            RegistrationResult registrationResult = _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            Assert.Equal(RegistrationResult.UsernameAlreadyTaken, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_UsernameAlreadyTaken_KeepsOnlyTheFirstPlayer()
        {
            _players.Add(CreatePlayer(Username, OtherEmail));

            _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            Assert.Single(_players.Players);
        }

        [Fact]
        public void RegisterPlayer_SameEmailSavedAtTheSameTime_ReturnsEmailAlreadyRegistered()
        {
            _players.FailsOnAdd = true;
            _players.RivalPlayer = CreatePlayer(OtherUsername, Email);

            RegistrationResult registrationResult = _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            Assert.Equal(RegistrationResult.EmailAlreadyRegistered, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_SameUsernameSavedAtTheSameTime_ReturnsUsernameAlreadyTaken()
        {
            _players.FailsOnAdd = true;
            _players.RivalPlayer = CreatePlayer(Username, OtherEmail);

            RegistrationResult registrationResult = _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            Assert.Equal(RegistrationResult.UsernameAlreadyTaken, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_SameEmailSavedAtTheSameTime_KeepsOnlyTheFirstPlayer()
        {
            _players.FailsOnAdd = true;
            _players.RivalPlayer = CreatePlayer(OtherUsername, Email);

            _service.RegisterPlayer(CreatePlayer(Username, Email), Password);

            Assert.Single(_players.Players);
        }

        [Fact]
        public void RegisterPlayer_SaveFailsWithoutDuplicate_ThrowsDataAccessException()
        {
            _players.FailsOnAdd = true;

            Assert.Throws<DataAccessException>(() => _service.RegisterPlayer(CreatePlayer(Username, Email), Password));
        }

        [Fact]
        public void RegisterPlayer_EmailWithOtherCase_ReturnsEmailAlreadyRegistered()
        {
            _players.Add(CreatePlayer(OtherUsername, Email));

            RegistrationResult registrationResult =
                _service.RegisterPlayer(CreatePlayer(Username, Email.ToUpperInvariant()), Password);

            Assert.Equal(RegistrationResult.EmailAlreadyRegistered, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_BlankUsername_ReturnsMissingRequiredField()
        {
            Player newPlayer = CreatePlayer(string.Empty, Email);

            RegistrationResult registrationResult = _service.RegisterPlayer(newPlayer, Password);

            Assert.Equal(RegistrationResult.MissingRequiredField, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_MalformedEmail_ReturnsInvalidEmail()
        {
            Player newPlayer = CreatePlayer(Username, InvalidEmail);

            RegistrationResult registrationResult = _service.RegisterPlayer(newPlayer, Password);

            Assert.Equal(RegistrationResult.InvalidEmail, registrationResult);
        }

        [Theory]
        [InlineData("", Email)]
        [InlineData(Username, InvalidEmail)]
        public void RegisterPlayer_InvalidData_SavesNothing(string username, string email)
        {
            _service.RegisterPlayer(CreatePlayer(username, email), Password);

            Assert.Empty(_players.Players);
        }

        [Fact]
        public void RegisterPlayer_UsernameAtTheLimit_ReturnsSuccess()
        {
            RegistrationResult registrationResult =
                _service.RegisterPlayer(CreatePlayer(_usernameAtTheLimit, Email), Password);

            Assert.Equal(RegistrationResult.Success, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_UsernameLongerThanTheLimit_ReturnsFieldTooLong()
        {
            RegistrationResult registrationResult =
                _service.RegisterPlayer(CreatePlayer(_tooLongUsername, Email), Password);

            Assert.Equal(RegistrationResult.FieldTooLong, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_EmailLongerThanTheLimit_ReturnsFieldTooLong()
        {
            RegistrationResult registrationResult =
                _service.RegisterPlayer(CreatePlayer(Username, _tooLongEmail), Password);

            Assert.Equal(RegistrationResult.FieldTooLong, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_FirstNameLongerThanTheLimit_ReturnsFieldTooLong()
        {
            Player newPlayer = CreatePlayer(Username, Email);
            newPlayer.FirstName = _tooLongName;

            RegistrationResult registrationResult = _service.RegisterPlayer(newPlayer, Password);

            Assert.Equal(RegistrationResult.FieldTooLong, registrationResult);
        }

        [Theory]
        [InlineData("Gabriel2")]
        [InlineData("<script>")]
        [InlineData("G")]
        public void RegisterPlayer_FirstNameWithDigitsSymbolsOrTooShort_ReturnsInvalidName(string firstName)
        {
            Player newPlayer = CreatePlayer(Username, Email);
            newPlayer.FirstName = firstName;

            RegistrationResult registrationResult = _service.RegisterPlayer(newPlayer, Password);

            Assert.Equal(RegistrationResult.InvalidName, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_LastNameWithDigits_ReturnsInvalidName()
        {
            Player newPlayer = CreatePlayer(Username, Email);
            newPlayer.LastName = LastNameWithNumber;

            RegistrationResult registrationResult = _service.RegisterPlayer(newPlayer, Password);

            Assert.Equal(RegistrationResult.InvalidName, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_NamesWithAccentsAndSeparators_ReturnsSuccess()
        {
            Player newPlayer = CreatePlayer(Username, Email);
            newPlayer.FirstName = FirstNameWithAccent;
            newPlayer.LastName = LastNameWithAccent;

            RegistrationResult registrationResult = _service.RegisterPlayer(newPlayer, Password);

            Assert.Equal(RegistrationResult.Success, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_InvalidName_SavesNothing()
        {
            Player newPlayer = CreatePlayer(Username, Email);
            newPlayer.FirstName = FirstNameWithNumber;

            _service.RegisterPlayer(newPlayer, Password);

            Assert.Empty(_players.Players);
        }

        [Fact]
        public void RegisterPlayer_FieldLongerThanTheLimit_SavesNothing()
        {
            _service.RegisterPlayer(CreatePlayer(_tooLongUsername, Email), Password);

            Assert.Empty(_players.Players);
        }

        [Fact]
        public void RegisterPlayer_UsernameWithSpaces_ReturnsInvalidUsername()
        {
            RegistrationResult registrationResult =
                _service.RegisterPlayer(CreatePlayer(UsernameWithSpaces, Email), Password);

            Assert.Equal(RegistrationResult.InvalidUsername, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_UsernameWithOffensiveWord_ReturnsOffensiveUsername()
        {
            RegistrationResult registrationResult =
                _service.RegisterPlayer(CreatePlayer(OffensiveUsername, Email), Password);

            Assert.Equal(RegistrationResult.OffensiveUsername, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_WeakPassword_ReturnsWeakPassword()
        {
            RegistrationResult registrationResult =
                _service.RegisterPlayer(CreatePlayer(Username, Email), WeakPassword);

            Assert.Equal(RegistrationResult.WeakPassword, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_WeakPassword_SavesNothing()
        {
            _service.RegisterPlayer(CreatePlayer(Username, Email), WeakPassword);

            Assert.Empty(_players.Players);
        }

        [Fact]
        public void RegisterPlayer_LastNameWithOnlySpaces_ReturnsMissingRequiredField()
        {
            Player newPlayer = CreatePlayer(Username, Email);
            newPlayer.LastName = WhitespaceOnly;

            RegistrationResult registrationResult = _service.RegisterPlayer(newPlayer, Password);

            Assert.Equal(RegistrationResult.MissingRequiredField, registrationResult);
        }

        [Fact]
        public void RegisterPlayer_PasswordWithOnlySpaces_ReturnsMissingRequiredField()
        {
            RegistrationResult registrationResult =
                _service.RegisterPlayer(CreatePlayer(Username, Email), WhitespaceOnly);

            Assert.Equal(RegistrationResult.MissingRequiredField, registrationResult);
        }

        [Fact]
        public void SendVerificationCode_RegisteredPlayer_SendsTheCodeToTheEmailOfThePlayer()
        {
            Player newPlayer = RegisterPlayer();

            _service.SendVerificationCode(newPlayer, _culture);

            Assert.Equal(Email, _emailService.Recipients.Single());
        }

        [Fact]
        public void SendVerificationCode_EmailDelivered_ReturnsTheCodeAsSent()
        {
            Player newPlayer = RegisterPlayer();

            RegistrationVerification verification = _service.SendVerificationCode(newPlayer, _culture);

            Assert.True(verification.IsCodeSent);
        }

        [Fact]
        public void SendVerificationCode_EmailCannotBeDelivered_ReturnsTheCodeAsNotSent()
        {
            Player newPlayer = RegisterPlayer();
            RegistrationService failingService = CreateFailingService();

            RegistrationVerification verification = failingService.SendVerificationCode(newPlayer, _culture);

            Assert.False(verification.IsCodeSent);
        }

        [Fact]
        public void SendVerificationCode_EmailCannotBeDelivered_KeepsTheChallengeToAskForTheCodeAgain()
        {
            Player newPlayer = RegisterPlayer();
            RegistrationService failingService = CreateFailingService();

            RegistrationVerification verification = failingService.SendVerificationCode(newPlayer, _culture);

            Assert.NotEmpty(verification.ChallengeId);
        }

        [Fact]
        public void SendVerificationCode_CodeOfTheEmail_IsValidForTheChallengeOfTheResult()
        {
            Player newPlayer = RegisterPlayer();
            RegistrationVerification verification = _service.SendVerificationCode(newPlayer, _culture);
            string code = _codeRegex.Match(_emailService.LastMessage.Body).Value;
            var verificationCode = new VerificationCode { Code = code, ChallengeId = verification.ChallengeId };

            TwoFactorValidationStatus validationStatusResult = _codeService.ValidateCode(Email, verificationCode);

            Assert.Equal(TwoFactorValidationStatus.Valid, validationStatusResult);
        }

        private RegistrationService CreateService(TwoFactorCodeService codeService)
        {
            return new RegistrationService(_players, new OffensiveWordFilter(new[] { OffensiveWord }), codeService);
        }

        private RegistrationService CreateFailingService()
        {
            var failingCodeService = new TwoFactorCodeService(
                new InMemoryBackupCodeRepository(),
                InMemoryEmailSenders.CreateTwoFactor(new InMemoryFailingEmailService()));

            return CreateService(failingCodeService);
        }

        private Player RegisterPlayer()
        {
            Player newPlayer = CreatePlayer(Username, Email);

            _service.RegisterPlayer(newPlayer, Password);

            return newPlayer;
        }

        private static Player CreatePlayer(string username, string email)
        {
            var player = new Player
            {
                Username = username,
                Email = email,
                FirstName = FirstName,
                LastName = LastName
            };

            return player;
        }
    }
}
