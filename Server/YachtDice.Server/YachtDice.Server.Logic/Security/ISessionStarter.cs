using System;

namespace YachtDice.Server.Logic.Security
{
    /// <summary>
    /// Starts the sessions of the players, with or without the code of the two-step verification.
    /// </summary>
    public interface ISessionStarter
    {
        /// <summary>
        /// Starts a session that works right away, for a login that does not need a code.
        /// </summary>
        /// <param name="playerName">Name of the player who logged in.</param>
        /// <returns>The secret token of the session.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        string Start(string playerName);

        /// <summary>
        /// Starts a session that only works after the player confirms the code of the two-step verification.
        /// </summary>
        /// <param name="playerName">Name of the player who logged in.</param>
        /// <param name="challengeId">Challenge that the code answers.</param>
        /// <returns>The secret token of the session.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        string StartPending(string playerName, string challengeId);

        /// <summary>
        /// Makes the pending session of a challenge work, after the player confirmed the code.
        /// </summary>
        /// <param name="challengeId">Challenge that the confirmed code answered.</param>
        void Activate(string challengeId);

        /// <summary>
        /// Finds the player that a verification challenge was issued to, while the verification is pending.
        /// </summary>
        /// <param name="challengeId">Identifier of the challenge that the client sent.</param>
        /// <param name="playerName">Name of the player, when the challenge is pending; empty otherwise.</param>
        /// <returns>True if the server issued the challenge and it was not completed yet.</returns>
        bool TryGetPendingPlayerName(string challengeId, out string playerName);
    }
}
