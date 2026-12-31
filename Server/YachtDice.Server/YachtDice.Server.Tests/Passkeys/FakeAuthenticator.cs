using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using YachtDice.Server.Logic.Passkeys;

namespace YachtDice.Server.Tests.Passkeys
{
    /// <summary>
    /// Authenticator that signs with a real ECDSA key, so the tests check the same cryptography that Windows Hello
    /// and the phones use.
    /// </summary>
    internal sealed class FakeAuthenticator : IDisposable
    {
        private const int CredentialIdSize = 16;
        private const int AaguidSize = 16;
        private const int ByteMask = 0xFF;
        private const int BitsPerByte = 8;
        private const int CounterSize = 4;
        private const int DerHighBit = 0x80;
        private const byte DerSequence = 0x30;
        private const byte DerInteger = 0x02;
        private const byte AttestedCredentialFlag = 0x40;
        private const int PartsInSignature = 2;
        private const byte ByteStringWithOneByteLength = 0x58;
        private const string ClientDataFormat =
            "{{\"type\":\"{0}\",\"challenge\":\"{1}\",\"origin\":\"{2}\",\"crossOrigin\":false}}";

        private static readonly byte[] _coseKeyStart =
            { 0xA5, 0x01, 0x02, 0x03, 0x26, 0x20, 0x01, 0x21, 0x58, 0x20 };
        private static readonly byte[] _coseKeySecondCoordinate = { 0x22, 0x58, 0x20 };
        private static readonly byte[] _attestationObjectStart =
        {
            0xA3,
            0x63, 0x66, 0x6D, 0x74, 0x64, 0x6E, 0x6F, 0x6E, 0x65,
            0x67, 0x61, 0x74, 0x74, 0x53, 0x74, 0x6D, 0x74, 0xA0,
            0x68, 0x61, 0x75, 0x74, 0x68, 0x44, 0x61, 0x74, 0x61,
            ByteStringWithOneByteLength
        };
        private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        /// <summary>
        /// Initializes an authenticator with a new key and a new credential.
        /// </summary>
        public FakeAuthenticator()
        {
            CredentialId = new byte[CredentialIdSize];

            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(CredentialId);
            }
        }

        /// <summary>
        /// Identifier of the credential of this authenticator.
        /// </summary>
        public byte[] CredentialId { get; }

        /// <summary>
        /// Creates the answer of a registration.
        /// </summary>
        /// <param name="challenge">Challenge that the server issued.</param>
        /// <param name="options">Values to change in the answer.</param>
        /// <returns>The answer of the authenticator.</returns>
        public PasskeyAttestation CreateAttestation(PasskeyChallenge challenge, AuthenticatorOptions options)
        {
            byte[] clientData = CreateClientData(ClientDataValidator.CreateClientDataType, challenge, options);
            byte[] authenticatorData = CreateAuthenticatorData(options, true);

            return new PasskeyAttestation
            {
                ChallengeId = challenge.ChallengeId,
                ClientDataJson = Base64Url.Encode(clientData),
                AttestationObject = Base64Url.Encode(CreateAttestationObject(authenticatorData)),
                Transport = options.Transport
            };
        }

        /// <summary>
        /// Creates the answer of a login.
        /// </summary>
        /// <param name="challenge">Challenge that the server issued.</param>
        /// <param name="options">Values to change in the answer.</param>
        /// <returns>The answer of the authenticator.</returns>
        public PasskeyAssertion CreateAssertion(PasskeyChallenge challenge, AuthenticatorOptions options)
        {
            byte[] clientData = CreateClientData(ClientDataValidator.GetClientDataType, challenge, options);
            byte[] authenticatorData = CreateAuthenticatorData(options, false);

            return new PasskeyAssertion
            {
                ChallengeId = challenge.ChallengeId,
                CredentialId = Base64Url.Encode(CredentialId),
                ClientDataJson = Base64Url.Encode(clientData),
                AuthenticatorData = Base64Url.Encode(authenticatorData),
                Signature = Base64Url.Encode(Sign(authenticatorData, clientData)),
                UserHandle = options.UserHandle
            };
        }

        /// <summary>
        /// Gives the public key of the authenticator in COSE format.
        /// </summary>
        /// <returns>The bytes of the key.</returns>
        public byte[] GetCoseKey()
        {
            ECParameters parameters = _key.ExportParameters(false);
            byte[] coseKey;

            using (var key = new MemoryStream())
            {
                key.Write(_coseKeyStart, 0, _coseKeyStart.Length);
                key.Write(parameters.Q.X, 0, parameters.Q.X.Length);
                key.Write(_coseKeySecondCoordinate, 0, _coseKeySecondCoordinate.Length);
                key.Write(parameters.Q.Y, 0, parameters.Q.Y.Length);
                coseKey = key.ToArray();
            }

            return coseKey;
        }

        /// <summary>
        /// Signs data with the key of the authenticator in the DER format.
        /// </summary>
        /// <param name="contentToSign">Data to sign.</param>
        /// <returns>The signature in DER format.</returns>
        public byte[] SignDer(byte[] contentToSign)
        {
            return ToDer(_key.SignData(contentToSign, HashAlgorithmName.SHA256));
        }

        /// <summary>
        /// Frees the key of the authenticator.
        /// </summary>
        public void Dispose()
        {
            _key.Dispose();
        }

        /// <summary>
        /// Converts a signature of fixed format into DER.
        /// </summary>
        /// <param name="fixedSignature">Signature with r followed by s.</param>
        /// <returns>The signature in DER format.</returns>
        public static byte[] ToDer(byte[] fixedSignature)
        {
            int half = fixedSignature.Length / PartsInSignature;
            byte[] firstPart = ToDerInteger(fixedSignature.Take(half).ToArray());
            byte[] secondPart = ToDerInteger(fixedSignature.Skip(half).ToArray());
            byte[] signature;

            using (var der = new MemoryStream())
            {
                der.WriteByte(DerSequence);
                der.WriteByte((byte)(firstPart.Length + secondPart.Length));
                der.Write(firstPart, 0, firstPart.Length);
                der.Write(secondPart, 0, secondPart.Length);
                signature = der.ToArray();
            }

            return signature;
        }

        private static byte[] ToDerInteger(byte[] integerBytes)
        {
            Func<byte, bool> isZero = numberByte => numberByte == 0;
            byte[] trimmedNumber = integerBytes.SkipWhile(isZero).ToArray();
            byte[] content = trimmedNumber;

            if (trimmedNumber.Length == 0)
            {
                content = new byte[] { 0 };
            }

            if ((content[0] & DerHighBit) != 0)
            {
                content = new byte[] { 0 }.Concat(content).ToArray();
            }

            return new byte[] { DerInteger, (byte)content.Length }.Concat(content).ToArray();
        }

        private static byte[] CreateClientData(
            string ceremonyType,
            PasskeyChallenge challenge,
            AuthenticatorOptions options)
        {
            string json = string.Format(
                ClientDataFormat,
                options.ClientDataType ?? ceremonyType,
                options.Challenge ?? challenge.Challenge,
                options.Origin);

            return Encoding.UTF8.GetBytes(json);
        }

        private byte[] CreateAuthenticatorData(AuthenticatorOptions options, bool includesCredential)
        {
            byte[] authenticatorData;

            using (var writtenData = new MemoryStream())
            {
                byte[] relyingPartyHash = ComputeHash(Encoding.UTF8.GetBytes(options.RelyingPartyId));

                writtenData.Write(relyingPartyHash, 0, relyingPartyHash.Length);
                writtenData.WriteByte(
                    (byte)(includesCredential ? options.Flags | AttestedCredentialFlag : options.Flags));

                for (int byteIndex = CounterSize - 1; byteIndex >= 0; byteIndex--)
                {
                    writtenData.WriteByte((byte)((options.SignCount >> (byteIndex * BitsPerByte)) & ByteMask));
                }

                if (includesCredential)
                {
                    writtenData.Write(new byte[AaguidSize], 0, AaguidSize);
                    writtenData.WriteByte((byte)(CredentialId.Length >> BitsPerByte));
                    writtenData.WriteByte((byte)(CredentialId.Length & ByteMask));
                    writtenData.Write(CredentialId, 0, CredentialId.Length);
                    byte[] coseKey = GetCoseKey();

                    writtenData.Write(coseKey, 0, coseKey.Length);
                }

                authenticatorData = writtenData.ToArray();
            }

            return authenticatorData;
        }

        private static byte[] CreateAttestationObject(byte[] authenticatorData)
        {
            byte[] attestationObject;

            using (var attestation = new MemoryStream())
            {
                attestation.Write(_attestationObjectStart, 0, _attestationObjectStart.Length);
                attestation.WriteByte((byte)authenticatorData.Length);
                attestation.Write(authenticatorData, 0, authenticatorData.Length);
                attestationObject = attestation.ToArray();
            }

            return attestationObject;
        }

        private static byte[] ComputeHash(byte[] contentToHash)
        {
            byte[] hash;

            using (SHA256 algorithm = SHA256.Create())
            {
                hash = algorithm.ComputeHash(contentToHash);
            }

            return hash;
        }

        private byte[] Sign(byte[] authenticatorData, byte[] clientData)
        {
            byte[] clientDataHash = ComputeHash(clientData);

            return SignDer(authenticatorData.Concat(clientDataHash).ToArray());
        }
    }
}
