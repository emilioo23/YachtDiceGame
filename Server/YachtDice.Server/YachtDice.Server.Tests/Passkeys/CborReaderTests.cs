using System;
using System.Collections.Generic;
using Xunit;
using YachtDice.Server.Logic.Passkeys;

namespace YachtDice.Server.Tests.Passkeys
{
    /// <summary>
    /// Rules of the reader of the CBOR data that the authenticators send.
    /// </summary>
    public class CborReaderTests
    {
        private const long TwoHundredFiftySix = 256;
        private const long MinusOne = -1;
        private const long MinusSeven = -7;
        private const long AlgorithmLabel = 3;
        private const string FormatText = "fmt";
        private static readonly byte[] _unsignedBytes = { 0x19, 0x01, 0x00 };
        private static readonly byte[] _negativeBytes = { 0x26 };
        private static readonly byte[] _textBytes = { 0x63, 0x66, 0x6D, 0x74 };
        private static readonly byte[] _mapBytes = { 0xA2, 0x01, 0x02, 0x03, 0x26 };
        private static readonly byte[] _truncatedBytes = { 0x58, 0x20, 0x01 };
        private static readonly byte[] _nullKeyBytes = { 0xA1, 0xF6, 0x01 };

        [Fact]
        public void ReadItem_UnsignedInteger_ReturnsTheNumber()
        {
            object itemExpected = TwoHundredFiftySix;

            object itemResult = new CborReader(_unsignedBytes).ReadItem();

            Assert.Equal(itemExpected, itemResult);
        }

        [Fact]
        public void ReadItem_NegativeInteger_ReturnsTheNegativeNumber()
        {
            object itemExpected = MinusSeven;

            object itemResult = new CborReader(_negativeBytes).ReadItem();

            Assert.Equal(itemExpected, itemResult);
        }

        [Fact]
        public void ReadItem_Text_ReturnsTheText()
        {
            object itemExpected = FormatText;

            object itemResult = new CborReader(_textBytes).ReadItem();

            Assert.Equal(itemExpected, itemResult);
        }

        [Fact]
        public void ReadItem_MapWithIntegerKeys_ReturnsTheValueOfTheKey()
        {
            object valueExpected = MinusSeven;
            var map = (Dictionary<object, object>)new CborReader(_mapBytes).ReadItem();

            object valueResult = map[AlgorithmLabel];

            Assert.Equal(valueExpected, valueResult);
        }

        [Fact]
        public void ReadItem_ByteStringLongerThanTheData_ThrowsFormatException()
        {
            var reader = new CborReader(_truncatedBytes);

            Assert.Throws<FormatException>(() => reader.ReadItem());
        }

        [Fact]
        public void ReadItem_MapWithNullKey_ThrowsFormatException()
        {
            var reader = new CborReader(_nullKeyBytes);

            Assert.Throws<FormatException>(() => reader.ReadItem());
        }

        [Fact]
        public void Constructor_NullData_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new CborReader(null));
        }
    }
}
