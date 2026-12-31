using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Passkeys;
using YachtDice.TwoFactorManagementServiceReference;
using YachtDice.Utils;
using static YachtDice.Passkeys.WebAuthnNative;

namespace YachtDice.Passkeys
{
    /// <summary>
    /// Creates and uses passkeys through the WebAuthn API of Windows. Windows shows its own dialog, where the
    /// player chooses Windows Hello or a phone, which asks for Face ID, a fingerprint or the PIN.
    /// </summary>
    public class WindowsPasskeyAuthenticator
    {
        private const int CancelledByUser = unchecked((int)0x80090036);
        private const int CancelledByWindows = unchecked((int)0x800704C7);
        private const int TimedOut = unchecked((int)0x800705B4);
        private const int EcdsaAlgorithm = PasskeyRules.EcdsaAlgorithm;
        private const int RsaAlgorithm = PasskeyRules.RsaAlgorithm;

        private readonly AppLogger _logger;

        /// <summary>
        /// Initializes the authenticator with its own logger.
        /// </summary>
        public WindowsPasskeyAuthenticator()
        {
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Says whether this Windows has the WebAuthn API.
        /// </summary>
        /// <returns>True if the passkeys can be used.</returns>
        public bool IsAvailable()
        {
            bool isAvailable;

            try
            {
                isAvailable = WebAuthNGetApiVersionNumber() >= StructureVersion;
            }
            catch (DllNotFoundException ex)
            {
                _logger.Warning(ex, LogMessages.WindowsPasskeyUnavailableLogMessage);
                isAvailable = false;
            }
            catch (EntryPointNotFoundException ex)
            {
                _logger.Warning(ex, LogMessages.WindowsPasskeyUnavailableLogMessage);
                isAvailable = false;
            }

            return isAvailable;
        }

        /// <summary>
        /// Asks Windows to create a passkey for the player.
        /// </summary>
        /// <param name="windowHandle">Window that owns the Windows dialog.</param>
        /// <param name="challenge">Challenge and data of the player that the server gave.</param>
        /// <returns>The answer that the server verifies, or null if the player cancelled.</returns>
        /// <exception cref="PasskeyException">Windows failed.</exception>
        public PasskeyAttestationData CreateCredential(IntPtr windowHandle, PasskeyChallengeData challenge)
        {
            if (challenge == null)
            {
                throw new ArgumentNullException(nameof(challenge), LogMessages.WindowsPasskeyNullChallengeMessage);
            }

            byte[] clientDataJson = PasskeyClientData.Create(PasskeyRules.CreateClientDataType, challenge.Challenge);
            IntPtr attestationPointer;
            PasskeyAttestationData attestation = null;
            int resultCode;

            using (var memory = new UnmanagedMemory())
            {
                RelyingParty relyingParty = BuildRelyingParty(memory);
                NativeUser user = BuildUser(memory, challenge);
                CoseParameters parameters = BuildParameters(memory);
                NativeClientData clientData = BuildClientData(memory, clientDataJson);
                MakeOptions options = BuildMakeOptions(memory, challenge);

                resultCode = WebAuthNAuthenticatorMakeCredential(
                    windowHandle,
                    ref relyingParty,
                    ref user,
                    ref parameters,
                    ref clientData,
                    ref options,
                    out attestationPointer);
            }

            if (!IsCancelled(resultCode))
            {
                var ceremony = new Ceremony(challenge.ChallengeId, clientDataJson);
                attestation = ReadAttestation(resultCode, attestationPointer, ceremony);
            }

            return attestation;
        }

        /// <summary>
        /// Asks Windows to sign the challenge with a passkey of the player.
        /// </summary>
        /// <param name="windowHandle">Window that owns the Windows dialog.</param>
        /// <param name="challenge">Challenge that the server gave.</param>
        /// <returns>The answer that the server verifies, or null if the player cancelled.</returns>
        /// <exception cref="PasskeyException">Windows failed.</exception>
        public PasskeyAssertionData GetAssertion(IntPtr windowHandle, PasskeyChallengeData challenge)
        {
            if (challenge == null)
            {
                throw new ArgumentNullException(nameof(challenge), LogMessages.WindowsPasskeyNullChallengeMessage);
            }

            byte[] clientDataJson = PasskeyClientData.Create(PasskeyRules.GetClientDataType, challenge.Challenge);
            IntPtr assertionPointer;
            PasskeyAssertionData assertion = null;
            int resultCode;

            using (var memory = new UnmanagedMemory())
            {
                NativeClientData clientData = BuildClientData(memory, clientDataJson);
                GetOptions options = BuildGetOptions();

                resultCode = WebAuthNAuthenticatorGetAssertion(
                    windowHandle,
                    PasskeyRules.RelyingPartyId,
                    ref clientData,
                    ref options,
                    out assertionPointer);
            }

            if (!IsCancelled(resultCode))
            {
                var ceremony = new Ceremony(challenge.ChallengeId, clientDataJson);
                assertion = ReadAssertion(resultCode, assertionPointer, ceremony);
            }

            return assertion;
        }

        private static RelyingParty BuildRelyingParty(UnmanagedMemory memory)
        {
            var relyingParty = new RelyingParty
            {
                Version = StructureVersion,
                Id = memory.CopyText(PasskeyRules.RelyingPartyId),
                Name = memory.CopyText(PasskeyRules.RelyingPartyName)
            };

            return relyingParty;
        }

        private static NativeUser BuildUser(UnmanagedMemory memory, PasskeyChallengeData challenge)
        {
            byte[] handle = DecodeOrThrow(challenge.UserHandle);

            var nativeUser = new NativeUser
            {
                Version = StructureVersion,
                IdSize = (uint)handle.Length,
                Id = memory.CopyBytes(handle),
                Name = memory.CopyText(challenge.UserName),
                DisplayName = memory.CopyText(challenge.UserName)
            };

            return nativeUser;
        }

        private static CoseParameters BuildParameters(UnmanagedMemory memory)
        {
            IntPtr credentialType = memory.CopyText(PublicKeyType);
            var coseParameters = new List<CoseParameter>
            {
                new CoseParameter
                {
                    Version = StructureVersion,
                    CredentialType = credentialType,
                    Algorithm = EcdsaAlgorithm
                },
                new CoseParameter
                {
                    Version = StructureVersion,
                    CredentialType = credentialType,
                    Algorithm = RsaAlgorithm
                }
            };

            var nativeParameters = new CoseParameters
            {
                Count = (uint)coseParameters.Count,
                Items = memory.CopyStructures(coseParameters)
            };

            return nativeParameters;
        }

        private static NativeClientData BuildClientData(UnmanagedMemory memory, byte[] clientDataJson)
        {
            var clientData = new NativeClientData
            {
                Version = StructureVersion,
                JsonSize = (uint)clientDataJson.Length,
                Json = memory.CopyBytes(clientDataJson),
                HashAlgorithm = memory.CopyText(HashAlgorithm)
            };

            return clientData;
        }

        private static MakeOptions BuildMakeOptions(UnmanagedMemory memory, PasskeyChallengeData challenge)
        {
            var excludedCredentials = new List<NativeCredential>();
            IntPtr credentialType = memory.CopyText(PublicKeyType);

            foreach (string credentialId in challenge.ExcludedCredentialIds ?? new string[0])
            {
                byte[] credentialIdBytes = DecodeOrThrow(credentialId);

                excludedCredentials.Add(new NativeCredential
                {
                    Version = StructureVersion,
                    IdSize = (uint)credentialIdBytes.Length,
                    Id = memory.CopyBytes(credentialIdBytes),
                    CredentialType = credentialType
                });
            }

            var registrationOptions = new MakeOptions
            {
                Version = StructureVersion,
                TimeoutMilliseconds = PasskeyRules.TimeoutMilliseconds,
                ExcludedCredentials = new CredentialList
                {
                    Count = (uint)excludedCredentials.Count,
                    Items = memory.CopyStructures(excludedCredentials)
                },
                Attachment = AttachmentAny,
                RequireResidentKey = NativeTrue,
                UserVerification = UserVerificationRequired,
                Attestation = AttestationNone
            };

            return registrationOptions;
        }

        private static GetOptions BuildGetOptions()
        {
            var loginOptions = new GetOptions
            {
                Version = StructureVersion,
                TimeoutMilliseconds = PasskeyRules.TimeoutMilliseconds,
                Attachment = AttachmentAny,
                UserVerification = UserVerificationRequired
            };

            return loginOptions;
        }

        private static PasskeyAttestationData ReadAttestation(int resultCode, IntPtr pointer, Ceremony ceremony)
        {
            PasskeyAttestationData attestation;

            ThrowIfFailed(resultCode, pointer);

            try
            {
                var native = (AttestationResult)Marshal.PtrToStructure(pointer, typeof(AttestationResult));

                attestation = new PasskeyAttestationData
                {
                    ChallengeId = ceremony.ChallengeId,
                    ClientDataJson = Base64Url.Encode(ceremony.ClientDataJson),
                    AttestationObject = ToText(native.AttestationObject, native.AttestationObjectSize),
                    Transport = ReadTransport(pointer, native.Version)
                };
            }
            finally
            {
                WebAuthNFreeCredentialAttestation(pointer);
            }

            return attestation;
        }

        private static int ReadTransport(IntPtr pointer, uint version)
        {
            int transport = UnknownTransport;

            if (version >= TransportAnswerVersion)
            {
                var detailed = (AttestationResultWithTransport)Marshal.PtrToStructure(
                    pointer,
                    typeof(AttestationResultWithTransport));

                transport = (int)detailed.UsedTransport;
            }

            return transport;
        }

        private static PasskeyAssertionData ReadAssertion(int resultCode, IntPtr pointer, Ceremony ceremony)
        {
            PasskeyAssertionData assertion;

            ThrowIfFailed(resultCode, pointer);

            try
            {
                var native = (AssertionResult)Marshal.PtrToStructure(pointer, typeof(AssertionResult));

                assertion = new PasskeyAssertionData
                {
                    ChallengeId = ceremony.ChallengeId,
                    CredentialId = ToText(native.Credential.Id, native.Credential.IdSize),
                    ClientDataJson = Base64Url.Encode(ceremony.ClientDataJson),
                    AuthenticatorData = ToText(native.AuthenticatorData, native.AuthenticatorDataSize),
                    Signature = ToText(native.Signature, native.SignatureSize),
                    UserHandle = ToText(native.UserId, native.UserIdSize)
                };
            }
            finally
            {
                WebAuthNFreeAssertion(pointer);
            }

            return assertion;
        }

        private static bool IsCancelled(int resultCode)
        {
            bool wasCancelled = resultCode == CancelledByUser || resultCode == CancelledByWindows;
            bool hasTimedOut = resultCode == TimedOut;

            return wasCancelled || hasTimedOut;
        }

        private static void ThrowIfFailed(int resultCode, IntPtr pointer)
        {
            if (resultCode < 0)
            {
                string failureMessage = string.Format(LogMessages.CallFailedMessage, resultCode);

                throw new PasskeyException(failureMessage);
            }

            if (pointer == IntPtr.Zero)
            {
                throw new PasskeyException(LogMessages.NoAnswerMessage);
            }
        }

        private static string ToText(IntPtr pointer, uint size)
        {
            var memoryBytes = new byte[size];

            if (size > 0)
            {
                Marshal.Copy(pointer, memoryBytes, 0, memoryBytes.Length);
            }

            return Base64Url.Encode(memoryBytes);
        }

        private static byte[] DecodeOrThrow(string encodedText)
        {
            if (!Base64Url.TryDecode(encodedText, out byte[] decodedBytes))
            {
                throw new PasskeyException(LogMessages.InvalidBase64Message);
            }

            return decodedBytes;
        }

        private sealed class Ceremony
        {
            public Ceremony(string challengeId, byte[] clientDataJson)
            {
                ChallengeId = challengeId;
                ClientDataJson = clientDataJson ?? throw new ArgumentNullException(nameof(clientDataJson),
                    LogMessages.NullClientDataMessage);
            }

            public string ChallengeId { get; }

            public byte[] ClientDataJson { get; }
        }
    }
}
