using System.Collections.Generic;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations that a login with a passkey needs.
    /// </summary>
    public interface IPasskeyLoginRepository : IPlayerLookup
    {
        /// <summary>
        /// Looks for the passkey that has the credential identifier.
        /// </summary>
        /// <param name="credentialId">Identifier of the credential, in base64url.</param>
        /// <returns>A list with the passkey, or an empty list if there is none.</returns>
        List<PasskeyRecord> FindByCredentialId(string credentialId);

        /// <summary>
        /// Saves the signature counter that the authenticator reported in its last use.
        /// </summary>
        /// <param name="passkeyId">Identifier of the passkey.</param>
        /// <param name="signCount">New value of the counter.</param>
        void SaveSignCount(int passkeyId, long signCount);
    }
}
