using Xunit;
using YachtDice.Server.Logic.Passkeys;

namespace YachtDice.Server.Tests.Passkeys
{
    /// <summary>
    /// Conversion of the signatures from DER to the fixed size that .NET needs.
    /// </summary>
    public class DerSignatureTests
    {
        private const int PartSize = 4;

        private static readonly byte[] _derWithLeadingZero =
            { 0x30, 0x0A, 0x02, 0x03, 0x00, 0x80, 0x01, 0x02, 0x03, 0x01, 0x02, 0x03 };
        private static readonly byte[] _expectedFixed = { 0x00, 0x00, 0x80, 0x01, 0x00, 0x01, 0x02, 0x03 };
        private static readonly byte[] _notASequence = { 0x31, 0x00 };
        private static readonly byte[] _withExtraBytes = { 0x30, 0x06, 0x02, 0x01, 0x01, 0x02, 0x01, 0x01, 0xFF };

        [Fact]
        public void TryConvert_DerWithLeadingZero_ReturnsRAndSPaddedToTheSameSize()
        {
            byte[] fixedSignatureExpected = _expectedFixed;

            DerSignature.TryConvert(_derWithLeadingZero, PartSize, out byte[] fixedSignatureResult);

            Assert.Equal(fixedSignatureExpected, fixedSignatureResult);
        }

        [Fact]
        public void TryConvert_NotASequence_ReturnsFalse()
        {
            bool isConverted = DerSignature.TryConvert(_notASequence, PartSize, out byte[] fixedSignature);

            Assert.False(isConverted);
        }

        [Fact]
        public void TryConvert_BytesAfterTheSequence_ReturnsFalse()
        {
            bool isConverted = DerSignature.TryConvert(_withExtraBytes, PartSize, out byte[] fixedSignature);

            Assert.False(isConverted);
        }
    }
}
