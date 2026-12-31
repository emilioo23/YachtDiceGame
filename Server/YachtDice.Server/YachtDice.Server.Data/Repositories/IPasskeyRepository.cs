using System.Collections.Generic;

namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Data access operations to register and remove the passkeys of the players. Only the public key is saved.
    /// </summary>
    public interface IPasskeyRepository : IPasskeyLoginRepository
    {
        /// <summary>
        /// Looks for the passkeys of a player.
        /// </summary>
        /// <param name="playerId">Identifier of the player.</param>
        /// <returns>The passkeys of the player; an empty list if there are none.</returns>
        List<PasskeyRecord> FindByPlayerId(int playerId);

        /// <summary>
        /// Saves a new passkey.
        /// </summary>
        /// <param name="passkeyRecord">Passkey to save.</param>
        void Add(PasskeyRecord passkeyRecord);

        /// <summary>
        /// Deletes a passkey.
        /// </summary>
        /// <param name="passkeyId">Identifier of the passkey.</param>
        void Delete(int passkeyId);
    }
}
