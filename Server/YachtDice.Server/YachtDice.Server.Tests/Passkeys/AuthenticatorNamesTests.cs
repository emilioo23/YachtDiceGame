using Xunit;
using YachtDice.Server.Logic.Passkeys;

namespace YachtDice.Server.Tests.Passkeys
{
    /// <summary>
    /// Names of the authenticators from the code that Windows reports.
    /// </summary>
    public class AuthenticatorNamesTests
    {
        private const int UnrecognizedTransport = 0x40;

        [Fact]
        public void GetName_InternalTransport_ReturnsWindowsHello()
        {
            string nameExpected = AuthenticatorNames.WindowsHelloName;

            string nameResult = AuthenticatorNames.GetName(AuthenticatorNames.InternalTransport);

            Assert.Equal(nameExpected, nameResult);
        }

        [Fact]
        public void GetName_HybridTransport_ReturnsPhone()
        {
            string nameExpected = AuthenticatorNames.PhoneName;

            string nameResult = AuthenticatorNames.GetName(AuthenticatorNames.HybridTransport);

            Assert.Equal(nameExpected, nameResult);
        }

        [Fact]
        public void GetName_UsbTransport_ReturnsSecurityKey()
        {
            string nameExpected = AuthenticatorNames.SecurityKeyName;

            string nameResult = AuthenticatorNames.GetName(AuthenticatorNames.UsbTransport);

            Assert.Equal(nameExpected, nameResult);
        }

        [Fact]
        public void GetName_NfcTransport_ReturnsSecurityKey()
        {
            string nameExpected = AuthenticatorNames.SecurityKeyName;

            string nameResult = AuthenticatorNames.GetName(AuthenticatorNames.NfcTransport);

            Assert.Equal(nameExpected, nameResult);
        }

        [Fact]
        public void GetName_BluetoothTransport_ReturnsSecurityKey()
        {
            string nameExpected = AuthenticatorNames.SecurityKeyName;

            string nameResult = AuthenticatorNames.GetName(AuthenticatorNames.BluetoothTransport);

            Assert.Equal(nameExpected, nameResult);
        }

        [Fact]
        public void GetName_UnknownTransport_ReturnsPasskey()
        {
            string nameExpected = AuthenticatorNames.UnknownName;

            string nameResult = AuthenticatorNames.GetName(AuthenticatorNames.UnknownTransport);

            Assert.Equal(nameExpected, nameResult);
        }

        [Fact]
        public void GetName_UnrecognizedTransport_ReturnsPasskey()
        {
            string nameExpected = AuthenticatorNames.UnknownName;

            string nameResult = AuthenticatorNames.GetName(UnrecognizedTransport);

            Assert.Equal(nameExpected, nameResult);
        }
    }
}
