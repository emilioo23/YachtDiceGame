using System;
using Xunit;
using YachtDice.Client.Logic.Authentication;

namespace YachtDice.Client.Tests.Authentication
{
    /// <summary>
    /// Checks made on the data of the password reset before calling the server.
    /// </summary>
    public class ResetPasswordValidatorTests
    {
        private const string Code = "123456";
        private const string Password = "New456!";
        private const string OtherPassword = "Other789!";
        private const string SixSpaces = "      ";
        private const string ShortCode = "123";

        [Fact]
        public void Validate_CompleteCodeAndMatchingPasswords_ReturnsValid()
        {
            PasswordChangeStatus statusResult = ValidateInput(Code, Password, Password);

            Assert.Equal(PasswordChangeStatus.Valid, statusResult);
        }

        [Theory]
        [InlineData("")]
        [InlineData("12345")]
        [InlineData("1234567")]
        [InlineData("12a456")]
        [InlineData(null)]
        public void Validate_CodeThatIsNotSixDigits_ReturnsIncompleteCode(string code)
        {
            PasswordChangeStatus statusResult = ValidateInput(code, Password, Password);

            Assert.Equal(PasswordChangeStatus.IncompleteCode, statusResult);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Validate_BlankPassword_ReturnsEmptyPassword(string password)
        {
            PasswordChangeStatus statusResult = ValidateInput(Code, password, password);

            Assert.Equal(PasswordChangeStatus.EmptyNewPassword, statusResult);
        }

        [Fact]
        public void Validate_ConfirmationDifferentFromPassword_ReturnsPasswordsDoNotMatch()
        {
            PasswordChangeStatus statusResult = ValidateInput(Code, Password, OtherPassword);

            Assert.Equal(PasswordChangeStatus.PasswordsDoNotMatch, statusResult);
        }

        [Fact]
        public void Validate_CodeOfSpaces_ReturnsIncompleteCode()
        {
            PasswordChangeStatus statusResult = ValidateInput(SixSpaces, Password, Password);

            Assert.Equal(PasswordChangeStatus.IncompleteCode, statusResult);
        }

        [Fact]
        public void Validate_CodeAndPasswordBothWrong_ReportsTheCodeFirst()
        {
            PasswordChangeStatus statusResult = ValidateInput(ShortCode, string.Empty, Password);

            Assert.Equal(PasswordChangeStatus.IncompleteCode, statusResult);
        }

        [Fact]
        public void Validate_BlankPasswordAndDifferentConfirmation_ReportsTheEmptyPassword()
        {
            PasswordChangeStatus statusResult = ValidateInput(Code, string.Empty, Password);

            Assert.Equal(PasswordChangeStatus.EmptyNewPassword, statusResult);
        }

        [Fact]
        public void Validate_NullConfirmation_ReturnsPasswordsDoNotMatch()
        {
            PasswordChangeStatus statusResult = ValidateInput(Code, Password, null);

            Assert.Equal(PasswordChangeStatus.PasswordsDoNotMatch, statusResult);
        }

        [Fact]
        public void Validate_ConfirmationWithOtherCase_ReturnsPasswordsDoNotMatch()
        {
            PasswordChangeStatus statusResult = ValidateInput(Code, Password, Password.ToUpperInvariant());

            Assert.Equal(PasswordChangeStatus.PasswordsDoNotMatch, statusResult);
        }

        private static PasswordChangeStatus ValidateInput(string code, string newPassword, string confirmation)
        {
            return ResetPasswordValidator.Validate(code, newPassword, confirmation);
        }
    }
}
