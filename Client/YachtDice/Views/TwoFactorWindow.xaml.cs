using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.Resources;
using AuthResendResult = YachtDice.AuthenticationServiceReference.ResendResultCode;
using AuthVerificationCode = YachtDice.AuthenticationServiceReference.VerificationCode;
using AuthVerificationResult = YachtDice.AuthenticationServiceReference.VerificationResultCode;
using TwoFactorResendResult = YachtDice.TwoFactorManagementServiceReference.ResendResultCode;
using TwoFactorVerificationCode = YachtDice.TwoFactorManagementServiceReference.VerificationCode;
using TwoFactorVerificationResult = YachtDice.TwoFactorManagementServiceReference.VerificationResultCode;

namespace YachtDice.Views
{
    /// <summary>
    /// Window where the player types the verification code received by email.
    /// </summary>
    public partial class TwoFactorWindow : Window
    {
        private const int MaxDigitsPerBox = 1;
        private const int FirstBoxIndex = 0;

        private readonly string _email;
        private readonly PlayerSession _session;
        private readonly string _challengeId;
        private readonly bool _isActivation;
        private readonly bool _isRegistration;

        private readonly AuthenticationGateway _authGateway;
        private readonly TwoFactorActivationGateway _activationGateway;

        private readonly TextBox[] _digitTextBoxes;

        private bool _isVerifying;

        /// <summary>
        /// Initializes the verification window for a pending login.
        /// </summary>
        /// <param name="challenge">Data of the verification code that was sent to the player.</param>
        /// <param name="authGateway">Connection to the service of the accounts.</param>
        /// <param name="activationGateway">Connection to the service that turns on the verification.</param>
        public TwoFactorWindow(
            VerificationChallenge challenge,
            AuthenticationGateway authGateway,
            TwoFactorActivationGateway activationGateway)
        {
            if (challenge == null)
            {
                throw new ArgumentNullException(nameof(challenge), LogMessages.TwoFactorNullChallengeMessage);
            }

            InitializeComponent();

            _authGateway = authGateway ?? throw new ArgumentNullException(nameof(authGateway),
                LogMessages.NullDependencyMessage);
            _activationGateway = activationGateway ?? throw new ArgumentNullException(nameof(activationGateway),
                LogMessages.NullDependencyMessage);
            _email = challenge.Email;
            _session = challenge.Session;
            _challengeId = challenge.ChallengeId;
            _isActivation = challenge.IsActivation;
            _isRegistration = challenge.IsRegistration;
            _digitTextBoxes = new[]
            {
                Digit1TextBox, Digit2TextBox, Digit3TextBox,
                Digit4TextBox, Digit5TextBox, Digit6TextBox
            };

            foreach (TextBox digitTextBox in _digitTextBoxes)
            {
                digitTextBox.MaxLength = MaxDigitsPerBox;
            }

            ShowDestination();
            BackupCodeTextBox.MaxLength = BackupCodeValidator.BackupCodeLength;

            LanguageSwitcherControl.ReopenWindowFunc =
                () => _session.Services.Windows.Create<TwoFactorWindow, VerificationChallenge>(challenge);
            Digit1TextBox.Focus();
        }

        private void ShowDestination()
        {
            DestinationEmailTextBlock.Text = _email;

            if (_isRegistration)
            {
                TitleTextBlock.Text = Strings.TwoFactor_RegistrationTitle;
            }
            else if (!_isActivation)
            {
                DestinationEmailTextBlock.Text = EmailMask.Mask(_email);
                UseBackupCodeLink.Visibility = Visibility.Visible;
            }
        }

        private void DigitTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void DigitTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var digitTextBox = (TextBox)sender;
            int digitIndex = Array.IndexOf(_digitTextBoxes, digitTextBox);
            bool isPaste = e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control;
            bool isEmptyBoxAfterFirst = digitTextBox.Text.Length == 0 && digitIndex > FirstBoxIndex;
            bool isBackOnEmptyBox = e.Key == Key.Back && isEmptyBoxAfterFirst;

            if (isPaste)
            {
                PasteCodeFromClipboard();
                e.Handled = true;
            }
            else if (isBackOnEmptyBox)
            {
                _digitTextBoxes[digitIndex - 1].Clear();
                _digitTextBoxes[digitIndex - 1].Focus();
                e.Handled = true;
            }
        }

        private async void DigitTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var digitTextBox = (TextBox)sender;
            int digitIndex = Array.IndexOf(_digitTextBoxes, digitTextBox);
            bool hasNextBox = digitIndex < _digitTextBoxes.Length - 1;

            if (!string.IsNullOrEmpty(digitTextBox.Text) && hasNextBox)
            {
                _digitTextBoxes[digitIndex + 1].Focus();
            }
            else if (IsCodeComplete())
            {
                await SubmitCodeAsync(ReadDigits());
            }
        }

        private async void VerifyButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsCodeComplete())
            {
                await SubmitCodeAsync(ReadDigits());
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, Strings.TwoFactor_ErrorIncompleteCode);
            }
        }

        private async void ResendLink_Click(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (_isActivation)
                {
                    TwoFactorResendResult result = await _activationGateway.ResendActivationCodeAsync(
                        _session.SessionToken,
                        _challengeId,
                        App.CurrentCultureCode);

                    HandleResendResult((AuthResendResult)(int)result);
                }
                else
                {
                    AuthResendResult result = await _authGateway.ResendCodeAsync(
                        _email,
                        _challengeId,
                        App.CurrentCultureCode);

                    HandleResendResult(result);
                }
            }
            catch (GatewayException ex)
            {
                CustomDialogWindow.ShowMessage(this, GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
        }

        private void UseBackupCodeLink_Click(object sender, MouseButtonEventArgs e)
        {
            BackupCodePanel.Visibility = Visibility.Visible;
            BackupCodeTextBox.Focus();
        }

        private async void UseBackupCodeButton_Click(object sender, RoutedEventArgs e)
        {
            string backupCode = BackupCodeTextBox.Text.Trim();

            if (BackupCodeValidator.IsValid(backupCode))
            {
                UseBackupCodeButton.IsEnabled = false;
                await SubmitCodeAsync(backupCode);
                UseBackupCodeButton.IsEnabled = true;
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, Strings.TwoFactor_ErrorInvalidBackupCode);
            }
        }

        private void BackLink_Click(object sender, MouseButtonEventArgs e)
        {
            if (_isActivation)
            {
                OpenSettingsWindow();
            }
            else
            {
                WindowNavigator.OpenLogin(this, _session.Services);
            }
        }

        private bool IsCodeComplete()
        {
            Func<TextBox, bool> hasDigit = digitTextBox => !string.IsNullOrEmpty(digitTextBox.Text);
            bool isComplete = _digitTextBoxes.All(hasDigit);

            return isComplete;
        }

        private string ReadDigits()
        {
            return string.Concat(_digitTextBoxes.Select(digitTextBox => digitTextBox.Text));
        }

        private async Task SubmitCodeAsync(string typedCode)
        {
            if (!_isVerifying)
            {
                _isVerifying = true;
                await VerifyCodeAsync(typedCode);
                _isVerifying = false;
            }
        }

        private async Task VerifyCodeAsync(string typedCode)
        {
            try
            {
                if (_isActivation)
                {
                    var verificationCode = new TwoFactorVerificationCode
                    {
                        Code = typedCode,
                        ChallengeId = _challengeId
                    };
                    TwoFactorVerificationResult result = await _activationGateway.ConfirmActivationAsync(
                        _session.SessionToken,
                        verificationCode);

                    HandleVerificationResult((AuthVerificationResult)(int)result);
                }
                else
                {
                    var verificationCode = new AuthVerificationCode { Code = typedCode, ChallengeId = _challengeId };
                    AuthVerificationResult result = await _authGateway.VerifyCodeAsync(_email, verificationCode);
                    HandleVerificationResult(result);
                }
            }
            catch (GatewayException ex)
            {
                CustomDialogWindow.ShowMessage(this, GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
        }

        private void HandleVerificationResult(AuthVerificationResult result)
        {
            switch (result)
            {
                case AuthVerificationResult.Valid:
                    CompleteVerification();
                    break;
                case AuthVerificationResult.Expired:
                    CustomDialogWindow.ShowMessage(this, Strings.TwoFactor_ErrorCodeExpired);
                    ClearDigits();
                    break;
                case AuthVerificationResult.Locked:
                    CustomDialogWindow.ShowMessage(this, Strings.Dialogs_TooManyAttempts);
                    ClearDigits();
                    break;
                default:
                    CustomDialogWindow.ShowMessage(this, Strings.Dialogs_IncorrectCode);
                    ClearDigits();
                    break;
            }
        }

        private void HandleResendResult(AuthResendResult result)
        {
            switch (result)
            {
                case AuthResendResult.CodeSent:
                    ClearDigits();
                    CustomDialogWindow.ShowMessage(this, Strings.TwoFactor_CodeResentMessage);
                    break;
                case AuthResendResult.ResendTooSoon:
                    CustomDialogWindow.ShowMessage(this, Strings.TwoFactor_ErrorResendTooSoon);
                    break;
                case AuthResendResult.PlayerNotFound:
                    CustomDialogWindow.ShowMessage(this, Strings.TwoFactor_ErrorVerificationEnded);
                    break;
                case AuthResendResult.VerificationLocked:
                    CustomDialogWindow.ShowMessage(this, Strings.Dialogs_TooManyAttempts);
                    break;
                default:
                    CustomDialogWindow.ShowMessage(this, Strings.TwoFactor_ErrorSendFailed);
                    break;
            }
        }

        private void CompleteVerification()
        {
            if (_isActivation)
            {
                CustomDialogWindow.ShowMessage(this, Strings.Settings_Security_TwoFactorEnabledMessage);
                OpenSettingsWindow();
            }
            else if (_isRegistration)
            {
                CustomDialogWindow.ShowMessage(this, Strings.Auth_SuccessRegister);
                WindowNavigator.OpenLogin(this, _session.Services);
            }
            else
            {
                OpenMenuWindow();
            }
        }

        private void OpenSettingsWindow()
        {
            SettingsWindow settingsWindow = _session.Services.Windows.Create<SettingsWindow, PlayerSession>(_session);

            settingsWindow.ShowSection(SettingsWindow.SecuritySection);
            WindowNavigator.SwitchTo(this, settingsWindow);
        }

        private void OpenMenuWindow()
        {
            WindowNavigator.OpenMenu(this, _session);
        }

        private void PasteCodeFromClipboard()
        {
            string clipboardText = string.Empty;

            if (Clipboard.ContainsText())
            {
                clipboardText = Clipboard.GetText();
            }

            var digits = new string(clipboardText.Where(char.IsDigit).Take(_digitTextBoxes.Length).ToArray());

            ClearDigits();

            for (int digitIndex = 0; digitIndex < digits.Length; digitIndex++)
            {
                _digitTextBoxes[digitIndex].Text = digits[digitIndex].ToString();
            }
        }

        private void ClearDigits()
        {
            foreach (TextBox digitTextBox in _digitTextBoxes)
            {
                digitTextBox.Clear();
            }

            Digit1TextBox.Focus();
        }
    }
}