using System;

namespace YachtDice.Server.Logic.Passkeys
{
    /// <summary>
    /// Data that the authenticator signs in every ceremony: the hash of the relying party, the flags, the signature
    /// counter and, when a passkey is created, the new credential.
    /// </summary>
    public sealed class AuthenticatorData
    {
        private const int RelyingPartyHashSize = 32;
        private const int FlagsOffset = 32;
        private const int CounterOffset = 33;
        private const int CounterSize = 4;
        private const int FixedPartSize = 37;
        private const int AaguidSize = 16;
        private const int CredentialLengthSize = 2;
        private const int ByteMask = 0xFF;
        private const int BitsPerByte = 8;
        private const byte UserPresentFlag = 0x01;
        private const byte UserVerifiedFlag = 0x04;
        private const byte AttestedCredentialFlag = 0x40;

        private AuthenticatorData()
        {
        }

        /// <summary>
        /// SHA-256 hash of the identifier of the relying party that the authenticator used.
        /// </summary>
        public byte[] RelyingPartyHash { get; private set; }

        /// <summary>
        /// Indicates that the player touched or approved the authenticator.
        /// </summary>
        public bool IsUserPresent { get; private set; }

        /// <summary>
        /// Indicates that the authenticator checked who the player is, with a face, a fingerprint or a PIN.
        /// </summary>
        public bool IsUserVerified { get; private set; }

        /// <summary>
        /// Number of times that the authenticator has signed; zero if it does not count.
        /// </summary>
        public long SignCount { get; private set; }

        /// <summary>
        /// Identifier of the new credential; null if the data does not carry a credential.
        /// </summary>
        public byte[] CredentialId { get; private set; }

        /// <summary>
        /// Public key of the new credential in COSE format; null if the data does not carry a credential.
        /// </summary>
        public byte[] CredentialPublicKey { get; private set; }

        /// <summary>
        /// Reads the authenticator data.
        /// </summary>
        /// <param name="authenticatorBytes">Bytes sent by the authenticator.</param>
        /// <param name="authenticatorData">The data that was read; null if the bytes are not valid.</param>
        /// <returns>True if the bytes are valid.</returns>
        public static bool TryParse(byte[] authenticatorBytes, out AuthenticatorData authenticatorData)
        {
            authenticatorData = null;

            if (authenticatorBytes != null && authenticatorBytes.Length >= FixedPartSize)
            {
                bool hasCredential = (authenticatorBytes[FlagsOffset] & AttestedCredentialFlag) != 0;

                authenticatorData = ReadFixedPart(authenticatorBytes);

                if (hasCredential && !TryReadCredential(authenticatorBytes, authenticatorData))
                {
                    authenticatorData = null;
                }
            }

            return authenticatorData != null;
        }

        private static AuthenticatorData ReadFixedPart(byte[] authenticatorBytes)
        {
            byte flags = authenticatorBytes[FlagsOffset];
            long counter = 0;

            for (int byteIndex = 0; byteIndex < CounterSize; byteIndex++)
            {
                counter = (counter << BitsPerByte) | (uint)(authenticatorBytes[CounterOffset + byteIndex] & ByteMask);
            }

            var relyingPartyHash = new byte[RelyingPartyHashSize];

            Array.Copy(authenticatorBytes, 0, relyingPartyHash, 0, RelyingPartyHashSize);

            var authenticatorData = new AuthenticatorData
            {
                RelyingPartyHash = relyingPartyHash,
                IsUserPresent = (flags & UserPresentFlag) != 0,
                IsUserVerified = (flags & UserVerifiedFlag) != 0,
                SignCount = counter
            };

            return authenticatorData;
        }

        private static bool TryReadCredential(byte[] authenticatorBytes, AuthenticatorData authenticatorData)
        {
            int lengthOffset = FixedPartSize + AaguidSize;
            bool isValid = authenticatorBytes.Length >= lengthOffset + CredentialLengthSize;

            if (isValid)
            {
                int credentialLength = (authenticatorBytes[lengthOffset] << BitsPerByte)
                    | authenticatorBytes[lengthOffset + 1];
                int credentialOffset = lengthOffset + CredentialLengthSize;

                isValid = credentialLength > 0
                    && credentialLength <= PasskeyRules.MaxCredentialIdSize
                    && credentialOffset + credentialLength < authenticatorBytes.Length;

                if (isValid)
                {
                    authenticatorData.CredentialId = new byte[credentialLength];
                    Array.Copy(
                        authenticatorBytes,
                        credentialOffset,
                        authenticatorData.CredentialId,
                        0,
                        credentialLength);
                    isValid = TryReadKey(authenticatorBytes, credentialOffset + credentialLength, authenticatorData);
                }
            }

            return isValid;
        }

        private static bool TryReadKey(byte[] authenticatorBytes, int keyOffset, AuthenticatorData authenticatorData)
        {
            var keyBytes = new byte[authenticatorBytes.Length - keyOffset];
            bool isValid;

            Array.Copy(authenticatorBytes, keyOffset, keyBytes, 0, keyBytes.Length);

            try
            {
                var reader = new CborReader(keyBytes);

                reader.ReadItem();
                authenticatorData.CredentialPublicKey = new byte[reader.Position];
                Array.Copy(keyBytes, 0, authenticatorData.CredentialPublicKey, 0, reader.Position);
                isValid = true;
            }
            catch (FormatException)
            {
                isValid = false;
            }

            return isValid;
        }
    }
}
