using System.Globalization;
using System.Linq;
using Xunit;
using YachtDice.Server.Data;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Logic.Security;
using YachtDice.Server.Logic.TwoFactor;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.TwoFactor
{
    /// <summary>
    /// A new account confirms its email with the code sent when it registers; an account that did not confirm it
    /// gets the code again at its next login.
    /// </summary>
    public class EmailVerificationTests
    {
        private const int PlayerId = 7;
        private const string Email = "ana.lopez@gmail.com";
        private const string Password = "Secret123!";
        private const string DisplayName = "analopez";
        private const string ChallengeId = "challenge-1";
        private const string OtherChallengeId = "challenge-2";
        private const string CultureName = "es-MX";

        private readonly InMemoryPlayerRepository _players = new InMemoryPlayerRepository();
        private readonly InMemoryEmailService _emailService = new InMemoryEmailService();
        private readonly TwoFactorCodeService _codeService;
        private readonly TwoFactorVerificationService _verificationService;
        private readonly LoginService _loginService;

        /// <summary>
        /// Prepares an account that registered and did not confirm its email yet.
        /// </summary>
        public EmailVerificationTests()
        {
            _codeService = new TwoFactorCodeService(
                new InMemoryBackupCodeRepository(),
                InMemoryEmailSenders.CreateTwoFactor(_emailService));
            _verificationService = new TwoFactorVerificationService(_players, _codeService);
            _loginService = new LoginService(_players, _verificationService, new LoginAttemptTracker(_players));
            _players.Add(new Player
            {
                Id = PlayerId,
                Email = Email,
                PwdHash = PasswordHasher.ComputeHash(Password),
                DisplayName = DisplayName,
                State = PlayerState.Unverified.ToString()
            });
        }

        [Fact]
        public void LoginPlayer_UnverifiedAccount_SendsTheVerificationCode()
        {
            var credentials = new LoginCredentials
            {
                Identifier = Email,
                Password = Password,
                Culture = new CultureInfo(CultureName)
            };

            LoginResult loginResult = _loginService.LoginPlayer(credentials);

            Assert.Equal(LoginStatus.VerificationCodeSent, loginResult.Status);
        }

        [Fact]
        public void VerifyPlayerCode_RightCode_ActivatesTheAccount()
        {
            string code = _codeService.GenerateCode(Email, ChallengeId);

            _verificationService.VerifyPlayerCode(
                Email,
                new VerificationCode { Code = code, ChallengeId = ChallengeId });

            Assert.Equal(PlayerState.Active.ToString(), _players.Players.Single().State);
        }

        [Fact]
        public void VerifyPlayerCode_CodeOfAnotherChallenge_ReturnsExpired()
        {
            string code = _codeService.GenerateCode(Email, ChallengeId);
            var verificationCode = new VerificationCode { Code = code, ChallengeId = OtherChallengeId };

            TwoFactorValidationStatus statusResult = _verificationService.VerifyPlayerCode(Email, verificationCode);

            Assert.Equal(TwoFactorValidationStatus.Expired, statusResult);
        }

        [Fact]
        public void VerifyPlayerCode_CodeOfAnotherChallenge_DoesNotDiscardTheCodeOfTheRightChallenge()
        {
            string code = _codeService.GenerateCode(Email, ChallengeId);
            _verificationService.VerifyPlayerCode(
                Email,
                new VerificationCode { Code = code, ChallengeId = OtherChallengeId });

            TwoFactorValidationStatus statusResult = _verificationService.VerifyPlayerCode(
                Email,
                new VerificationCode { Code = code, ChallengeId = ChallengeId });

            Assert.Equal(TwoFactorValidationStatus.Valid, statusResult);
        }
    }
}
