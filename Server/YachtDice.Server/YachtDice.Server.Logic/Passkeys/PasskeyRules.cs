namespace YachtDice.Server.Logic.Passkeys
{
    /// <summary>
    /// Limits of the passkeys and identifiers that the client and the server share.
    /// </summary>
    public static class PasskeyRules
    {
        /// <summary>
        /// Identifier of the relying party. The authenticators sign it inside every response, so the client and
        /// the server must use exactly the same text.
        /// </summary>
        public const string RelyingPartyId = "yachtdice.localhost";

        /// <summary>
        /// Maximum number of passkeys that one player can register.
        /// </summary>
        public const int MaxPasskeysPerPlayer = 5;

        /// <summary>
        /// Number of random bytes of every challenge.
        /// </summary>
        public const int ChallengeSize = 32;

        /// <summary>
        /// Minutes that the player has to finish a ceremony before the challenge stops working.
        /// </summary>
        public const int ChallengeMinutes = 5;

        /// <summary>
        /// Maximum number of challenges waiting for an answer. It stops anybody from filling the memory of the
        /// server by asking for challenges and never answering.
        /// </summary>
        public const int MaxPendingChallenges = 500;

        /// <summary>
        /// Maximum size in bytes of the identifier of a passkey; encoded in base64url it fills the 400 characters
        /// of its column in the database.
        /// </summary>
        public const int MaxCredentialIdSize = 300;

        /// <summary>
        /// Identifier of the ECDSA with P-256 and SHA-256 algorithm in the COSE registry.
        /// </summary>
        public const int EcdsaAlgorithm = -7;

        /// <summary>
        /// Identifier of the RSASSA-PKCS1-v1_5 with SHA-256 algorithm in the COSE registry.
        /// </summary>
        public const int RsaAlgorithm = -257;
    }
}
