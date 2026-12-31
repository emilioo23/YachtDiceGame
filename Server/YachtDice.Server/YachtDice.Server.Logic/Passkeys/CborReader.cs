using System;
using System.Collections.Generic;
using System.Text;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Passkeys
{
    /// <summary>
    /// Reads the small part of CBOR that WebAuthn uses: integers, byte strings, texts, arrays, maps and the simple
    /// values true, false and null. The data comes from the client, so every length is checked before it is used.
    /// </summary>
    public sealed class CborReader
    {
        private const int RootDepth = 0;
        private const int MaxDepth = 6;
        private const int MaxItems = 64;
        private const int MajorShift = 5;
        private const int AdditionalMask = 0x1F;
        private const int OneByteCount = 1;
        private const int TwoByteCount = 2;
        private const int FourByteCount = 4;
        private const int OneByteLength = 24;
        private const int TwoBytesLength = 25;
        private const int FourBytesLength = 26;
        private const int EightBytesLength = 27;
        private const int MajorUnsigned = 0;
        private const int MajorNegative = 1;
        private const long NegativeBase = -1;
        private const int MajorBytes = 2;
        private const int MajorText = 3;
        private const int MajorArray = 4;
        private const int MajorMap = 5;
        private const int MajorSimple = 7;
        private const int SimpleFalse = 20;
        private const int SimpleTrue = 21;
        private const int SimpleNull = 22;
        private const int BitsPerByte = 8;

        private readonly byte[] _data;
        private int _position;

        /// <summary>
        /// Initializes a reader that starts at the first byte of the data.
        /// </summary>
        /// <param name="cborBytes">Bytes to read.</param>
        /// <exception cref="ArgumentNullException">The data is null.</exception>
        public CborReader(byte[] cborBytes)
        {
            _data = cborBytes ?? throw new ArgumentNullException(
                nameof(cborBytes),
                LogMessages.CborReaderNullDataMessage);
        }

        /// <summary>
        /// Number of bytes read so far.
        /// </summary>
        public int Position => _position;

        /// <summary>
        /// Reads the next item. Integers are long, byte strings are byte[], texts are string, arrays are
        /// List of object, maps are Dictionary of object and object, and the simple values are bool or null.
        /// </summary>
        /// <returns>The item that was read.</returns>
        /// <exception cref="FormatException">The data ended early or uses something that is not supported.</exception>
        public object ReadItem()
        {
            return ReadItem(RootDepth);
        }

        private object ReadItem(int depth)
        {
            if (depth > MaxDepth)
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            int initial = ReadByte();

            return ReadMajorType(initial >> MajorShift, initial & AdditionalMask, depth);
        }

        private object ReadMajorType(int majorType, int additionalInformation, int depth)
        {
            object item;

            switch (majorType)
            {
                case MajorUnsigned:
                    item = ReadArgument(additionalInformation);
                    break;
                case MajorNegative:
                    item = NegativeBase - ReadArgument(additionalInformation);
                    break;
                case MajorBytes:
                    item = ReadBytes(ReadLength(additionalInformation));
                    break;
                case MajorText:
                    item = Encoding.UTF8.GetString(ReadBytes(ReadLength(additionalInformation)));
                    break;
                case MajorArray:
                    item = ReadArray(ReadLength(additionalInformation), depth);
                    break;
                case MajorMap:
                    item = ReadMap(ReadLength(additionalInformation), depth);
                    break;
                case MajorSimple:
                    item = ReadSimple(additionalInformation);
                    break;
                default:
                    throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            return item;
        }

        private int ReadByte()
        {
            if (_position >= _data.Length)
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            int nextByte = _data[_position];

            _position++;

            return nextByte;
        }

        private byte[] ReadBytes(int length)
        {
            if (length > _data.Length - _position)
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            var bytes = new byte[length];

            Array.Copy(_data, _position, bytes, 0, length);
            _position += length;

            return bytes;
        }

        private int ReadLength(int additionalInformation)
        {
            long length = ReadArgument(additionalInformation);

            if (length > _data.Length)
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            return (int)length;
        }

        private long ReadArgument(int additionalInformation)
        {
            long argument;

            if (additionalInformation < OneByteLength)
            {
                argument = additionalInformation;
            }
            else if (additionalInformation == OneByteLength)
            {
                argument = ReadNumber(OneByteCount);
            }
            else if (additionalInformation == TwoBytesLength)
            {
                argument = ReadNumber(TwoByteCount);
            }
            else if (additionalInformation == FourBytesLength)
            {
                argument = ReadNumber(FourByteCount);
            }
            else if (additionalInformation == EightBytesLength)
            {
                argument = ReadNumber(BitsPerByte);
            }
            else
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            return argument;
        }

        private long ReadNumber(int byteCount)
        {
            ulong number = 0;

            for (int byteIndex = 0; byteIndex < byteCount; byteIndex++)
            {
                number = (number << BitsPerByte) | (uint)ReadByte();
            }

            if (number > long.MaxValue)
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            return (long)number;
        }

        private List<object> ReadArray(int itemCount, int depth)
        {
            if (itemCount > MaxItems)
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            var arrayItems = new List<object>();

            for (int itemIndex = 0; itemIndex < itemCount; itemIndex++)
            {
                arrayItems.Add(ReadItem(depth + 1));
            }

            return arrayItems;
        }

        private Dictionary<object, object> ReadMap(int pairCount, int depth)
        {
            if (pairCount > MaxItems)
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            var map = new Dictionary<object, object>();

            var pairIndex = 0;
            var hasInvalidKey = false;

            while (pairIndex < pairCount && !hasInvalidKey)
            {
                object key = ReadItem(depth + 1);

                hasInvalidKey = key == null;

                if (!hasInvalidKey)
                {
                    map[key] = ReadItem(depth + 1);
                }

                pairIndex++;
            }

            if (hasInvalidKey)
            {
                throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            return map;
        }

        private static object ReadSimple(int additionalInformation)
        {
            object simpleValue;

            switch (additionalInformation)
            {
                case SimpleFalse:
                    simpleValue = false;
                    break;
                case SimpleTrue:
                    simpleValue = true;
                    break;
                case SimpleNull:
                    simpleValue = null;
                    break;
                default:
                    throw new FormatException(LogMessages.CborReaderInvalidDataMessage);
            }

            return simpleValue;
        }
    }
}
