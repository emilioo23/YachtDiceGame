using System;
using System.Linq;
using Xunit;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.Data
{
    /// <summary>
    /// Behavior of the data layer when the server runs without its configuration. The tests clear the database
    /// variables of the process, so every repository must fail with the exception that the services turn into the
    /// database fault.
    /// </summary>
    public class PlayerRepositoryTests : IDisposable
    {
        private const string Username = "emilioalvarez";
        private const string ServerVariable = "YACHTDICE_DB_SERVER";
        private const string UserVariable = "YACHTDICE_DB_USER";
        private const string PasswordVariable = "YACHTDICE_DB_PASSWORD";
        private const int PlayerId = 1;
        private const int AvatarId = 1;
        private const string Email = "emilioalvarez@gmail.com";

        private static readonly string[] _databaseVariables =
        {
            ServerVariable,
            UserVariable,
            PasswordVariable
        };

        private readonly PlayerLookup _lookup = new PlayerLookup();
        private readonly PlayerRegistrationRepository _registrations = new PlayerRegistrationRepository();
        private readonly PlayerProfileRepository _profiles = new PlayerProfileRepository();
        private readonly PlayerAvatarRepository _avatars = new PlayerAvatarRepository();
        private readonly PlayerStateRepository _states = new PlayerStateRepository();
        private readonly string[] _savedValues;

        /// <summary>
        /// Removes the variables of the connection to the database, so the repository finds none, and keeps their
        /// values to put them back when the test ends.
        /// </summary>
        public PlayerRepositoryTests()
        {
            _savedValues = _databaseVariables.Select(Environment.GetEnvironmentVariable).ToArray();

            foreach (string variable in _databaseVariables)
            {
                Environment.SetEnvironmentVariable(variable, null);
            }
        }

        /// <summary>
        /// Puts back the variables of the connection to the database.
        /// </summary>
        public void Dispose()
        {
            for (int variableIndex = 0; variableIndex < _databaseVariables.Length; variableIndex++)
            {
                Environment.SetEnvironmentVariable(_databaseVariables[variableIndex], _savedValues[variableIndex]);
            }
        }

        [Fact]
        public void FindByUsername_WithoutConnectionString_ThrowsDataAccessException()
        {
            Assert.Throws<DataAccessException>(() => _lookup.FindByUsername(Username));
        }

        [Fact]
        public void SaveAvatar_WithoutConnectionString_ThrowsDataAccessException()
        {
            Assert.Throws<DataAccessException>(() => _avatars.SaveAvatar(PlayerId, AvatarId));
        }

        [Fact]
        public void Delete_WithoutConnectionString_ThrowsDataAccessException()
        {
            Assert.Throws<DataAccessException>(() => _profiles.Delete(PlayerId));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void FindByEmail_BlankEmail_ThrowsArgumentException(string email)
        {
            Assert.Throws<ArgumentException>(() => _lookup.FindByEmail(email));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void FindByName_BlankName_ThrowsArgumentException(string name)
        {
            Assert.Throws<ArgumentException>(() => _lookup.FindByName(name));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void FindByUsername_BlankUsername_ThrowsArgumentException(string username)
        {
            Assert.Throws<ArgumentException>(() => _lookup.FindByUsername(username));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void EmailExists_BlankEmail_ThrowsArgumentException(string email)
        {
            Assert.Throws<ArgumentException>(() => _registrations.EmailExists(email));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void UsernameExists_BlankUsername_ThrowsArgumentException(string username)
        {
            Assert.Throws<ArgumentException>(() => _registrations.UsernameExists(username));
        }

        [Fact]
        public void Add_NullPlayer_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _registrations.Add(null));
        }

        [Fact]
        public void FindByEmail_WithoutConnectionString_ThrowsDataAccessException()
        {
            Assert.Throws<DataAccessException>(() => _lookup.FindByEmail(Email));
        }

        [Fact]
        public void EmailExists_WithoutConnectionString_ThrowsDataAccessException()
        {
            Assert.Throws<DataAccessException>(() => _registrations.EmailExists(Email));
        }

        [Fact]
        public void HasTwoFactorEnabled_WithoutConnectionString_ThrowsDataAccessException()
        {
            Assert.Throws<DataAccessException>(() => _states.HasTwoFactorEnabled(PlayerId));
        }

        [Fact]
        public void SaveTwoFactorEnabled_WithoutConnectionString_ThrowsDataAccessException()
        {
            Assert.Throws<DataAccessException>(() => _states.SaveTwoFactorEnabled(PlayerId, true));
        }
    }
}
