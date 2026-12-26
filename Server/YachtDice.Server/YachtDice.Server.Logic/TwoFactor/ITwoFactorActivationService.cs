using System.Globalization;

namespace YachtDice.Server.Logic.TwoFactor
{
    /// <summary>
    /// Defines the steps that turn the two-step verification on.
    /// </summary>
    public interface ITwoFactorActivationService
    {
        /// <summary>
        /// Sends a code to the player's email to confirm that the player wants to turn the verification on.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="culture">Language in which the email is written.</param>
        /// <returns>Outcome of the request and the data of the challenge.</returns>
        TwoFactorActivationResult StartActivation(string displayName, CultureInfo culture);

        /// <summary>
        /// Checks the code entered by the player and, if it is correct, turns the verification on.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="verificationCode">Code entered by the player and the activation challenge it answers.</param>
        /// <returns>Result of the validation.</returns>
        TwoFactorValidationStatus ConfirmActivation(string displayName, VerificationCode verificationCode);

        /// <summary>
        /// Sends a new code while the player is turning the verification on.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="delivery">Activation challenge and language in which the email is written.</param>
        /// <returns>Outcome of the resend attempt.</returns>
        ResendCodeStatus ResendActivationCode(string displayName, CodeDelivery delivery);
    }
}
