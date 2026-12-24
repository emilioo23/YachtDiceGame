using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Xml;

namespace YachtDice.Server.Logic.Passkeys
{
    /// <summary>
    /// Checks the data that the client signs in every ceremony of a passkey: the type, the challenge and the
    /// origin.
    /// </summary>
    public static class ClientDataValidator
    {
        /// <summary>
        /// Origin written by the client in the client data of every ceremony.
        /// </summary>
        public const string Origin = "https://yachtdice.localhost";

        /// <summary>
        /// Value of the type field of the client data when a passkey is created.
        /// </summary>
        public const string CreateClientDataType = "webauthn.create";

        /// <summary>
        /// Value of the type field of the client data when a passkey is used to log in.
        /// </summary>
        public const string GetClientDataType = "webauthn.get";

        private const int MaxClientDataSize = 2048;

        /// <summary>
        /// Checks the client data of one ceremony.
        /// </summary>
        /// <param name="clientDataJson">Bytes of the client data JSON.</param>
        /// <param name="expectedType">Type that the ceremony must have.</param>
        /// <param name="expectedChallenge">Challenge that the server issued.</param>
        /// <returns>True if the type, the challenge and the origin are the expected ones.</returns>
        public static bool IsValid(byte[] clientDataJson, string expectedType, byte[] expectedChallenge)
        {
            var isValid = false;

            if (clientDataJson != null && expectedChallenge != null && clientDataJson.Length <= MaxClientDataSize)
            {
                ClientData clientData = Read(clientDataJson);

                isValid = clientData != null && MatchesExpected(clientData, expectedType, expectedChallenge);
            }

            return isValid;
        }

        private static bool MatchesExpected(ClientData clientData, string expectedType, byte[] expectedChallenge)
        {
            bool hasExpectedType = clientData.Type == expectedType;
            bool hasExpectedChallenge = clientData.Challenge == Base64Url.Encode(expectedChallenge);
            bool hasExpectedOrigin = clientData.Origin == Origin;

            return hasExpectedType && hasExpectedChallenge && hasExpectedOrigin;
        }

        private static ClientData Read(byte[] clientDataJson)
        {
            ClientData clientData;

            try
            {
                using (var stream = new MemoryStream(clientDataJson))
                {
                    clientData = new DataContractJsonSerializer(typeof(ClientData)).ReadObject(stream) as ClientData;
                }
            }
            catch (SerializationException)
            {
                clientData = null;
            }
            catch (XmlException)
            {
                clientData = null;
            }

            return clientData;
        }

        [DataContract]
        private sealed class ClientData
        {
            [DataMember(Name = "type")]
            public string Type { get; set; }

            [DataMember(Name = "challenge")]
            public string Challenge { get; set; }

            [DataMember(Name = "origin")]
            public string Origin { get; set; }
        }
    }
}
