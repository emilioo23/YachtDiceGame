using System;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Logic.Authentication
{
    /// <summary>
    /// Outcome of sending the verification code to a player who has just registered.
    /// </summary>
    public class RegistrationVerification
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RegistrationVerification"/> class.
        /// </summary>
        /// <param name="challengeId">Identifier of the challenge that the code answers.</param>
        /// <param name="isCodeSent">True if the email with the code was delivered to the mail server.</param>
        public RegistrationVerification(string challengeId, bool isCodeSent)
        {
            ChallengeId = challengeId ?? throw new ArgumentNullException(nameof(challengeId),
                LogMessages.NullChallengeIdMessage);
            IsCodeSent = isCodeSent;
        }

        /// <summary>
        /// Identifier of the challenge that the code answers. The player can ask for the code again with it even
        /// when the email could not be delivered.
        /// </summary>
        public string ChallengeId { get; }

        /// <summary>
        /// Indicates whether the email with the code was delivered to the mail server.
        /// </summary>
        public bool IsCodeSent { get; }
    }
}
