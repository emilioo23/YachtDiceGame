using System;
using Xunit;
using YachtDice.Client.Logic.Authentication;

namespace YachtDice.Client.Tests.Authentication
{
    /// <summary>
    /// Search of the field that the player forgot to fill.
    /// </summary>
    public class RequiredFieldFinderTests
    {
        private const string Identifier = "gabriel";
        private const string Password = "New456!";

        [Fact]
        public void FindFirstEmpty_EveryFieldWithText_ReturnsNone()
        {
            AccountField fieldResult = FindEmptyLoginField(Identifier, Password);

            Assert.Equal(AccountField.None, fieldResult);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void FindFirstEmpty_BlankPassword_ReturnsPassword(string password)
        {
            AccountField fieldResult = FindEmptyLoginField(Identifier, password);

            Assert.Equal(AccountField.Password, fieldResult);
        }

        [Fact]
        public void FindFirstEmpty_BlankIdentifier_ReturnsIdentifier()
        {
            AccountField fieldResult = FindEmptyLoginField(string.Empty, Password);

            Assert.Equal(AccountField.Identifier, fieldResult);
        }

        [Fact]
        public void FindFirstEmpty_EveryFieldBlank_ReturnsTheFirstOne()
        {
            AccountField fieldResult = FindEmptyLoginField(string.Empty, string.Empty);

            Assert.Equal(AccountField.Identifier, fieldResult);
        }

        [Fact]
        public void FindFirstEmpty_NoFields_ReturnsNone()
        {
            AccountField fieldResult = RequiredFieldFinder.FindFirstEmpty(Array.Empty<RequiredField>());

            Assert.Equal(AccountField.None, fieldResult);
        }

        [Fact]
        public void FindFirstEmpty_NullFields_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => RequiredFieldFinder.FindFirstEmpty(null));
        }

        private static AccountField FindEmptyLoginField(string identifier, string password)
        {
            var fields = new[]
            {
                new RequiredField(AccountField.Identifier, identifier),
                new RequiredField(AccountField.Password, password)
            };

            return RequiredFieldFinder.FindFirstEmpty(fields);
        }
    }
}
