using Xunit;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Messages that name the field that the player left empty.
    /// </summary>
    public class RequiredFieldMessagesTests
    {
        [Fact]
        public void GetMessage_EmptyIdentifier_AsksForTheIdentifier()
        {
            string messageResult = RequiredFieldMessages.GetMessage(AccountField.Identifier);

            Assert.Equal(Strings.Auth_ErrorEmptyIdentifier, messageResult);
        }

        [Fact]
        public void GetMessage_EmptyFirstName_AsksForTheFirstName()
        {
            string messageResult = RequiredFieldMessages.GetMessage(AccountField.FirstName);

            Assert.Equal(Strings.Auth_ErrorEmptyFirstName, messageResult);
        }

        [Fact]
        public void GetMessage_EmptyLastName_AsksForTheLastName()
        {
            string messageResult = RequiredFieldMessages.GetMessage(AccountField.LastName);

            Assert.Equal(Strings.Auth_ErrorEmptyLastName, messageResult);
        }

        [Fact]
        public void GetMessage_EmptyUsername_AsksForTheUsername()
        {
            string messageResult = RequiredFieldMessages.GetMessage(AccountField.Username);

            Assert.Equal(Strings.Profile_UsernameRequired, messageResult);
        }

        [Fact]
        public void GetMessage_EmptyEmail_AsksForTheEmail()
        {
            string messageResult = RequiredFieldMessages.GetMessage(AccountField.Email);

            Assert.Equal(Strings.Auth_ErrorEmptyEmail, messageResult);
        }

        [Fact]
        public void GetMessage_EmptyPassword_AsksForThePassword()
        {
            string messageResult = RequiredFieldMessages.GetMessage(AccountField.Password);

            Assert.Equal(Strings.Auth_ErrorEmptyPassword, messageResult);
        }

        [Fact]
        public void GetMessage_NoEmptyField_ReturnsTheGeneralMessage()
        {
            string messageResult = RequiredFieldMessages.GetMessage(AccountField.None);

            Assert.Equal(Strings.Auth_ErrorRequiredFields, messageResult);
        }
    }
}
