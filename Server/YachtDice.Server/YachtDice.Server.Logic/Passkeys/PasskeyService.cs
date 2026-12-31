using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using YachtDice.Server.Data;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Logic.Security;

namespace YachtDice.Server.Logic.Passkeys
{
    /// <summary>
    /// Registers the passkeys of the players and lets them log in with a passkey. A passkey proves the device and,
    /// because the authenticator checks the face, the fingerprint or the PIN, also the player; so the login with
    /// a passkey does not ask for the code of the email.
    /// </summary>
    public class PasskeyService : IPasskeyService, IPasskeyLoginService
    {
        private const string DeviceNameFormat = "{0} {1}";
        private const string DateFormat = "yyyy-MM-dd";
        private const string AttestationAuthDataKey = "authData";
        private const int UnknownPlayerId = 0;
        private const int HandleSize = 4;
        private const int ByteMask = 0xFF;
        private const int BitsPerByte = 8;

        private readonly IPasskeyRepository _passkeyRepository;
        private readonly PasskeyChallengeStore _challengeStore;
        private readonly LoginAttemptTracker _attemptTracker;
        private readonly AppLogger _logger;

        /// <summary>
        /// Initializes the service with the components it needs.
        /// </summary>
        /// <param name="passkeyRepository">Repository used to read and save passkeys and to find players.</param>
        /// <param name="challengeStore">Store of the challenges that wait for an answer.</param>
        /// <param name="attemptTracker">Counter of wrong passwords, shared by all the logins of the server.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PasskeyService(
            IPasskeyRepository passkeyRepository,
            PasskeyChallengeStore challengeStore,
            LoginAttemptTracker attemptTracker)
        {
            _passkeyRepository = passkeyRepository
                ?? throw new ArgumentNullException(nameof(passkeyRepository), LogMessages.PasskeyNullDependencyMessage);
            _challengeStore = challengeStore
                ?? throw new ArgumentNullException(nameof(challengeStore), LogMessages.PasskeyNullDependencyMessage);
            _attemptTracker = attemptTracker
                ?? throw new ArgumentNullException(nameof(attemptTracker), LogMessages.PasskeyNullDependencyMessage);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Issues the challenge to create a passkey for a player who is logged in.
        /// </summary>
        /// <param name="displayName">Name of the player of the session.</param>
        /// <returns>The challenge and the data of the player.</returns>
        public PasskeyChallenge BeginRegistration(string displayName)
        {
            Player player = PlayerSearch.FindByName(_passkeyRepository, displayName);
            PasskeyChallenge challenge;

            if (player == null)
            {
                challenge = new PasskeyChallenge(PasskeyStartStatus.PlayerNotFound);
            }
            else
            {
                challenge = CreateRegistrationChallenge(player);
            }

            return challenge;
        }

        /// <summary>
        /// Checks the answer of the authenticator and saves the new passkey.
        /// </summary>
        /// <param name="displayName">Name of the player of the session.</param>
        /// <param name="attestation">Answer of the authenticator.</param>
        /// <returns>Outcome of the registration.</returns>
        /// <exception cref="ArgumentNullException">The answer is null.</exception>
        public PasskeyRegistrationStatus CompleteRegistration(string displayName, PasskeyAttestation attestation)
        {
            if (attestation == null)
            {
                throw new ArgumentNullException(nameof(attestation), LogMessages.NullAttestationMessage);
            }

            Player player = PlayerSearch.FindByName(_passkeyRepository, displayName);
            PasskeyRegistrationStatus status;

            if (player == null)
            {
                status = PasskeyRegistrationStatus.PlayerNotFound;
            }
            else if (!TryTakeRegistrationChallenge(attestation, player, out PendingChallenge pendingChallenge))
            {
                _logger.Warning(LogMessages.PasskeyExpiredLogMessage);
                status = PasskeyRegistrationStatus.ChallengeExpired;
            }
            else
            {
                status = SaveNewPasskey(player, attestation, pendingChallenge);
            }

            return status;
        }

        /// <summary>
        /// Lists the passkeys of a player.
        /// </summary>
        /// <param name="displayName">Name of the player of the session.</param>
        /// <returns>The passkeys; empty if the player does not exist.</returns>
        public List<PasskeySummary> ListPasskeys(string displayName)
        {
            Player player = PlayerSearch.FindByName(_passkeyRepository, displayName);
            var summaries = new List<PasskeySummary>();

            if (player != null)
            {
                summaries = _passkeyRepository
                    .FindByPlayerId(player.Id)
                    .Select(passkeyRecord => new PasskeySummary
                    {
                        Id = passkeyRecord.Id,
                        Name = passkeyRecord.DeviceName
                    })
                    .ToList();
            }

            return summaries;
        }

        /// <summary>
        /// Removes a passkey of the player after checking the password.
        /// </summary>
        /// <param name="displayName">Name of the player of the session.</param>
        /// <param name="passkeyId">Identifier of the passkey to remove.</param>
        /// <param name="password">Current password of the player.</param>
        /// <returns>Outcome of the removal.</returns>
        public PasskeyRemovalStatus RemovePasskey(string displayName, int passkeyId, string password)
        {
            Player player = PlayerSearch.FindByName(_passkeyRepository, displayName);
            PasskeyRemovalStatus status;

            if (player == null)
            {
                status = PasskeyRemovalStatus.PlayerNotFound;
            }
            else if (string.IsNullOrEmpty(password) || !PasswordHasher.Verify(password, player.PwdHash))
            {
                _logger.Warning(LogMessages.PasskeyWrongPasswordLogMessage);
                status = PasskeyRemovalStatus.InvalidPassword;
            }
            else
            {
                status = DeletePasskeyOf(player, passkeyId);
                LogRemoval(status, player);
            }

            return status;
        }

        /// <summary>
        /// Issues the challenge to log in with a passkey. The player is not known yet.
        /// </summary>
        /// <returns>The challenge.</returns>
        public PasskeyChallenge BeginLogin()
        {
            PasskeyChallenge challenge;

            if (_challengeStore.TryIssue(PasskeyPurpose.Login, UnknownPlayerId, out PendingChallenge pendingChallenge))
            {
                challenge = new PasskeyChallenge(PasskeyStartStatus.Created)
                {
                    ChallengeId = pendingChallenge.Id,
                    Challenge = Base64Url.Encode(pendingChallenge.Challenge)
                };
            }
            else
            {
                challenge = new PasskeyChallenge(PasskeyStartStatus.Busy);
            }

            return challenge;
        }

        /// <summary>
        /// Checks the answer of the authenticator and, if it is valid, completes the login.
        /// </summary>
        /// <param name="assertion">Answer of the authenticator.</param>
        /// <returns>Result of the login attempt.</returns>
        /// <exception cref="ArgumentNullException">The answer is null.</exception>
        public LoginResult CompleteLogin(PasskeyAssertion assertion)
        {
            if (assertion == null)
            {
                throw new ArgumentNullException(nameof(assertion), LogMessages.NullAttestationMessage);
            }

            bool isUsable = _challengeStore.TryTake(
                assertion.ChallengeId,
                PasskeyPurpose.Login,
                out PendingChallenge pendingChallenge);
            LoginResult result;

            if (isUsable)
            {
                result = CheckAssertion(assertion, pendingChallenge);
            }
            else
            {
                result = Reject(LogMessages.PasskeyExpiredLogMessage);
            }

            return result;
        }

        private bool TryTakeRegistrationChallenge(
            PasskeyAttestation attestation,
            Player player,
            out PendingChallenge pendingChallenge)
        {
            bool isUsable = _challengeStore.TryTake(
                attestation.ChallengeId,
                PasskeyPurpose.Registration,
                out pendingChallenge);

            return isUsable && pendingChallenge.PlayerId == player.Id;
        }

        private void LogRemoval(PasskeyRemovalStatus status, Player player)
        {
            if (status == PasskeyRemovalStatus.Removed)
            {
                _logger.Info(string.Format(CultureInfo.InvariantCulture, LogMessages.RemovedLogFormat, player.Id));
            }
        }

        private PasskeyRemovalStatus DeletePasskeyOf(Player player, int passkeyId)
        {
            Func<PasskeyRecord, bool> isPasskeyToRemove = passkey => passkey.Id == passkeyId;
            PasskeyRecord passkeyRecord = _passkeyRepository
                .FindByPlayerId(player.Id)
                .FirstOrDefault(isPasskeyToRemove);
            PasskeyRemovalStatus status = PasskeyRemovalStatus.PasskeyNotFound;

            if (passkeyRecord != null)
            {
                _passkeyRepository.Delete(passkeyRecord.Id);
                status = PasskeyRemovalStatus.Removed;
            }

            return status;
        }

        private PasskeyChallenge CreateRegistrationChallenge(Player player)
        {
            List<PasskeyRecord> playerPasskeys = _passkeyRepository.FindByPlayerId(player.Id);
            PasskeyChallenge challenge;

            if (playerPasskeys.Count >= PasskeyRules.MaxPasskeysPerPlayer)
            {
                challenge = new PasskeyChallenge(PasskeyStartStatus.TooManyPasskeys);
            }
            else if (_challengeStore.TryIssue(
                PasskeyPurpose.Registration,
                player.Id,
                out PendingChallenge pendingChallenge))
            {
                challenge = DescribeRegistration(player, pendingChallenge, playerPasskeys);
            }
            else
            {
                challenge = new PasskeyChallenge(PasskeyStartStatus.Busy);
            }

            return challenge;
        }

        private static PasskeyChallenge DescribeRegistration(
            Player player,
            PendingChallenge pendingChallenge,
            List<PasskeyRecord> playerPasskeys)
        {
            var challenge = new PasskeyChallenge(PasskeyStartStatus.Created)
            {
                ChallengeId = pendingChallenge.Id,
                Challenge = Base64Url.Encode(pendingChallenge.Challenge),
                UserHandle = EncodeHandle(player.Id),
                UserName = player.DisplayName,
                ExcludedCredentialIds = playerPasskeys.Select(passkeyRecord => passkeyRecord.CredentialId).ToList()
            };

            return challenge;
        }

        private PasskeyRegistrationStatus SaveNewPasskey(
            Player player,
            PasskeyAttestation attestation,
            PendingChallenge pendingChallenge)
        {
            AuthenticatorData authenticatorData = ReadAttestation(attestation, pendingChallenge);
            PasskeyPublicKey publicKey = null;
            PasskeyRegistrationStatus status;

            if (authenticatorData == null
                || !PasskeyPublicKey.TryParse(authenticatorData.CredentialPublicKey, out publicKey))
            {
                _logger.Warning(LogMessages.BadRegistrationLogMessage);
                status = PasskeyRegistrationStatus.InvalidResponse;
            }
            else
            {
                PasskeyRecord passkeyRecord = BuildRecord(player, authenticatorData, publicKey);

                passkeyRecord.DeviceName = BuildDeviceName(attestation.Transport);
                status = Store(player, passkeyRecord);
            }

            return status;
        }

        private static PasskeyRecord BuildRecord(
            Player player,
            AuthenticatorData authenticatorData,
            PasskeyPublicKey publicKey)
        {
            var passkeyRecord = new PasskeyRecord
            {
                PlayerId = player.Id,
                CredentialId = Base64Url.Encode(authenticatorData.CredentialId),
                PublicKey = Base64Url.Encode(publicKey.ToBytes()),
                SignCount = authenticatorData.SignCount
            };

            return passkeyRecord;
        }

        private static string BuildDeviceName(int transport)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                DeviceNameFormat,
                AuthenticatorNames.GetName(transport),
                DateTime.UtcNow.ToString(DateFormat, CultureInfo.InvariantCulture));
        }

        private PasskeyRegistrationStatus Store(Player player, PasskeyRecord passkeyRecord)
        {
            PasskeyRegistrationStatus status;

            if (_passkeyRepository.FindByPlayerId(player.Id).Count >= PasskeyRules.MaxPasskeysPerPlayer)
            {
                status = PasskeyRegistrationStatus.TooManyPasskeys;
            }
            else if (_passkeyRepository.FindByCredentialId(passkeyRecord.CredentialId).Any())
            {
                status = PasskeyRegistrationStatus.AlreadyRegistered;
            }
            else
            {
                _passkeyRepository.Add(passkeyRecord);
                status = PasskeyRegistrationStatus.Registered;
                _logger.Info(string.Format(CultureInfo.InvariantCulture, LogMessages.RegisteredLogFormat, player.Id));
            }

            return status;
        }

        private static AuthenticatorData ReadAttestation(
            PasskeyAttestation attestation,
            PendingChallenge pendingChallenge)
        {
            AuthenticatorData authenticatorData = null;
            byte[] clientData = null;
            byte[] attestationObject = null;
            AuthenticatorData parsedData = null;

            bool isDecoded = Base64Url.TryDecode(attestation.ClientDataJson, out clientData)
                && Base64Url.TryDecode(attestation.AttestationObject, out attestationObject);
            bool isClientDataValid = isDecoded
                && ClientDataValidator.IsValid(
                    clientData,
                    ClientDataValidator.CreateClientDataType,
                    pendingChallenge.Challenge);
            bool isReadable = isClientDataValid && TryReadAuthenticatorData(attestationObject, out parsedData);

            if (isReadable && IsAcceptable(parsedData) && parsedData.CredentialId != null)
            {
                authenticatorData = parsedData;
            }

            return authenticatorData;
        }

        private static bool TryReadAuthenticatorData(byte[] attestationObject, out AuthenticatorData authenticatorData)
        {
            var isValid = false;

            authenticatorData = null;

            try
            {
                var map = new CborReader(attestationObject).ReadItem() as Dictionary<object, object>;

                object authData = null;
                bool hasAuthData = map != null
                    && map.TryGetValue(AttestationAuthDataKey, out authData)
                    && authData is byte[];

                isValid = hasAuthData && AuthenticatorData.TryParse((byte[])authData, out authenticatorData);
            }
            catch (FormatException)
            {
                isValid = false;
            }

            return isValid;
        }

        private static bool IsAcceptable(AuthenticatorData authenticatorData)
        {
            byte[] expectedHash = ComputeHash(Encoding.UTF8.GetBytes(PasskeyRules.RelyingPartyId));

            bool isForThisGame = authenticatorData.RelyingPartyHash.SequenceEqual(expectedHash);
            bool isUserConfirmed = authenticatorData.IsUserPresent && authenticatorData.IsUserVerified;

            return isForThisGame && isUserConfirmed;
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

        private LoginResult CheckAssertion(PasskeyAssertion assertion, PendingChallenge pendingChallenge)
        {
            PasskeyRecord passkeyRecord = FindRecord(assertion);
            ParsedAssertion parsedAssertion = ParseAssertion(assertion, pendingChallenge);
            LoginResult result;

            if (passkeyRecord == null)
            {
                result = Reject(LogMessages.UnknownCredentialLogMessage);
            }
            else if (parsedAssertion == null || !IsSignatureValid(parsedAssertion, passkeyRecord))
            {
                result = Reject(LogMessages.BadAssertionLogMessage);
            }
            else
            {
                result = CompleteWith(passkeyRecord, parsedAssertion.Data);
            }

            return result;
        }

        private PasskeyRecord FindRecord(PasskeyAssertion assertion)
        {
            PasskeyRecord passkeyRecord = null;

            if (Base64Url.TryDecode(assertion.CredentialId, out byte[] credentialId))
            {
                passkeyRecord = _passkeyRepository.FindByCredentialId(Base64Url.Encode(credentialId)).FirstOrDefault();
            }

            return passkeyRecord;
        }

        private static ParsedAssertion ParseAssertion(PasskeyAssertion assertion, PendingChallenge pendingChallenge)
        {
            ParsedAssertion parsedAssertion = null;
            byte[] clientData = null;
            byte[] authenticatorBytes = null;
            byte[] signature = null;
            AuthenticatorData authenticatorData = null;

            bool isDecoded = Base64Url.TryDecode(assertion.ClientDataJson, out clientData)
                && Base64Url.TryDecode(assertion.AuthenticatorData, out authenticatorBytes)
                && Base64Url.TryDecode(assertion.Signature, out signature);
            bool isClientDataValid = isDecoded
                && ClientDataValidator.IsValid(
                    clientData,
                    ClientDataValidator.GetClientDataType,
                    pendingChallenge.Challenge);
            bool isReadable = isClientDataValid
                && AuthenticatorData.TryParse(authenticatorBytes, out authenticatorData);

            if (isReadable && IsAcceptable(authenticatorData))
            {
                parsedAssertion = new ParsedAssertion
                {
                    Data = authenticatorData,
                    UserHandle = assertion.UserHandle,
                    Signature = signature,
                    SignedData = BuildSignedData(authenticatorBytes, clientData)
                };
            }

            return parsedAssertion;
        }

        private static bool IsSignatureValid(ParsedAssertion parsedAssertion, PasskeyRecord passkeyRecord)
        {
            byte[] coseKey = null;
            PasskeyPublicKey publicKey = null;
            bool hasKey = IsHandleValid(parsedAssertion.UserHandle, passkeyRecord.PlayerId)
                && Base64Url.TryDecode(passkeyRecord.PublicKey, out coseKey)
                && PasskeyPublicKey.TryParse(coseKey, out publicKey);

            return hasKey && publicKey.Verify(parsedAssertion.SignedData, parsedAssertion.Signature);
        }

        private static byte[] BuildSignedData(byte[] authenticatorBytes, byte[] clientData)
        {
            byte[] clientDataHash = ComputeHash(clientData);
            var signedData = new byte[authenticatorBytes.Length + clientDataHash.Length];

            Array.Copy(authenticatorBytes, 0, signedData, 0, authenticatorBytes.Length);
            Array.Copy(clientDataHash, 0, signedData, authenticatorBytes.Length, clientDataHash.Length);

            return signedData;
        }

        private static bool IsHandleValid(string userHandle, int playerId)
        {
            var isValid = true;

            if (!string.IsNullOrEmpty(userHandle))
            {
                isValid = userHandle == EncodeHandle(playerId);
            }

            return isValid;
        }

        private static string EncodeHandle(int playerId)
        {
            var handle = new byte[HandleSize];

            for (int byteIndex = 0; byteIndex < HandleSize; byteIndex++)
            {
                handle[HandleSize - 1 - byteIndex] = (byte)((playerId >> (byteIndex * BitsPerByte)) & ByteMask);
            }

            return Base64Url.Encode(handle);
        }

        private LoginResult CompleteWith(PasskeyRecord passkeyRecord, AuthenticatorData authenticatorData)
        {
            LoginLock currentLock = _attemptTracker.GetLock(passkeyRecord.PlayerId, DateTime.UtcNow);
            bool usesCounter = passkeyRecord.SignCount > 0 || authenticatorData.SignCount > 0;
            bool isCounterBack = usesCounter && authenticatorData.SignCount <= passkeyRecord.SignCount;
            LoginResult result;

            if (isCounterBack)
            {
                result = Reject(LogMessages.ClonedLogMessage);
            }
            else if (currentLock != LoginLock.None)
            {
                result = Reject(LogMessages.PasskeyLockedLogMessage, LoginAttemptTracker.ToStatus(currentLock));
            }
            else
            {
                _passkeyRepository.SaveSignCount(passkeyRecord.Id, authenticatorData.SignCount);
                _logger.Info(string.Format(CultureInfo.InvariantCulture, LogMessages.PasskeyLoggedInLogFormat,
                    passkeyRecord.PlayerId));
                result = new LoginResult(
                    LoginStatus.LoggedIn,
                    passkeyRecord.PlayerDisplayName,
                    passkeyRecord.PlayerFirstName ?? string.Empty);
            }

            return result;
        }

        private LoginResult Reject(string logMessage)
        {
            return Reject(logMessage, LoginStatus.InvalidPasskey);
        }

        private LoginResult Reject(string logMessage, LoginStatus status)
        {
            _logger.Warning(logMessage);

            return new LoginResult(status, string.Empty);
        }

        private sealed class ParsedAssertion
        {
            public AuthenticatorData Data { get; set; }

            public string UserHandle { get; set; }

            public byte[] Signature { get; set; }

            public byte[] SignedData { get; set; }
        }
    }
}
