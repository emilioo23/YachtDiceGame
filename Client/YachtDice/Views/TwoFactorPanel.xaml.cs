using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings that turns the two-step verification on or off and creates the backup codes.
    /// </summary>
    public partial class TwoFactorPanel : UserControl
    {
        private readonly PlayerSession _session;
        private readonly TwoFactorManagementGateway _managementGateway;
        private readonly TwoFactorActivationGateway _activationGateway;
        private bool _isTwoFactorEnabled;

        /// <summary>
        /// Initializes the panel without data.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="managementGateway">Connection to the state of the verification.</param>
        /// <param name="activationGateway">Connection to the steps that turn it on.</param>
        public TwoFactorPanel(
            PlayerSession session,
            TwoFactorManagementGateway managementGateway,
            TwoFactorActivationGateway activationGateway)
        {
            InitializeComponent();
            TwoFactorPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _managementGateway = managementGateway ?? throw new ArgumentNullException(nameof(managementGateway),
                LogMessages.NullDependencyMessage);
            _activationGateway = activationGateway ?? throw new ArgumentNullException(nameof(activationGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Asks the server for the data of the panel and shows it.
        /// </summary>
        /// <returns>A task that finishes when the data is shown.</returns>
        public async Task LoadAsync()
        {
            try
            {
                bool isEnabled = await _managementGateway.IsTwoFactorEnabledAsync(_session.SessionToken);
                ShowTwoFactorState(isEnabled);

                if (isEnabled)
                {
                    ShowBackupCodeCount(await _managementGateway.CountBackupCodesAsync(_session.SessionToken));
                }
            }
            catch (GatewayException ex)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
        }

        private void ShowTwoFactorState(bool isEnabled)
        {
            _isTwoFactorEnabled = isEnabled;
            TwoFactorToggleButton.Content = isEnabled
                ? Strings.Settings_Security_ButtonTwoFactorDisable
                : Strings.Settings_Security_ButtonTwoFactorEnable;
            TwoFactorPasswordBox.Visibility = isEnabled ? Visibility.Visible : Visibility.Collapsed;
            TwoFactorToggleButton.IsEnabled = true;
            CreateBackupCodesButton.IsEnabled = isEnabled;

            if (!isEnabled)
            {
                BackupCodesStatusTextBlock.Text = Strings.Settings_Security_BackupCodesOff;
                BackupCodesTextBox.Clear();
                BackupCodesTextBox.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowBackupCodeCount(int codeCount)
        {
            BackupCodesStatusTextBlock.Text = string.Format(Strings.Settings_Security_BackupCodesLeft, codeCount);
        }

        private async Task StartTwoFactorActivationAsync()
        {
            TwoFactorActivationData data = await _activationGateway.StartTwoFactorActivationAsync(
                _session.SessionToken,
                App.CurrentCultureCode);

            if (data.Code == TwoFactorActivationResultCode.CodeSent)
            {
                var challenge = new VerificationChallenge
                {
                    Email = data.MaskedEmail,
                    Session = _session,
                    ChallengeId = data.ChallengeId,
                    IsActivation = true
                };

                WindowNavigator.SwitchTo(
                    Window.GetWindow(this),
                    _session.Services.Windows.Create<TwoFactorWindow, VerificationChallenge>(challenge));
            }
            else if (data.Code == TwoFactorActivationResultCode.AlreadyEnabled)
            {
                ShowTwoFactorState(true);
            }
            else
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), GetActivationMessage(data.Code));
            }
        }

        private async Task DisableTwoFactorAsync()
        {
            TwoFactorChangeResultCode result = await _managementGateway.DisableTwoFactorAsync(
                _session.SessionToken,
                TwoFactorPasswordBox.Password);

            if (result == TwoFactorChangeResultCode.Success)
            {
                TwoFactorPasswordBox.Clear();
                ShowTwoFactorState(false);
                CustomDialogWindow.ShowMessage(
                    Window.GetWindow(this),
                    Strings.Settings_Security_TwoFactorDisabledMessage);
            }
            else if (result == TwoFactorChangeResultCode.InvalidPassword)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Dialogs_InvalidCredentials);
            }
            else
            {
                CustomDialogWindow.ShowMessage(
                    Window.GetWindow(this),
                    Strings.Settings_Security_TwoFactorUnavailableMessage);
            }
        }

        private static string GetActivationMessage(TwoFactorActivationResultCode resultCode)
        {
            string message;

            switch (resultCode)
            {
                case TwoFactorActivationResultCode.PlayerNotFound:
                    message = Strings.Settings_Security_TwoFactorUnavailableMessage;
                    break;
                case TwoFactorActivationResultCode.VerificationLocked:
                    message = Strings.Dialogs_TooManyAttempts;
                    break;
                case TwoFactorActivationResultCode.CodeSendFailed:
                    message = Strings.TwoFactor_ErrorSendFailed;
                    break;
                default:
                    message = Strings.Dialogs_UnexpectedError;
                    break;
            }

            return message;
        }

        private async void TwoFactorToggleButton_Click(object sender, RoutedEventArgs e)
        {
            TwoFactorToggleButton.IsEnabled = false;

            try
            {
                if (_isTwoFactorEnabled)
                {
                    await DisableTwoFactorAsync();
                }
                else
                {
                    await StartTwoFactorActivationAsync();
                }
            }
            catch (GatewayException ex)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
            finally
            {
                TwoFactorToggleButton.IsEnabled = true;
            }
        }

        private async void CreateBackupCodesButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(TwoFactorPasswordBox.Password))
            {
                CustomDialogWindow.ShowMessage(
                    Window.GetWindow(this),
                    Strings.Settings_Security_BackupCodesPasswordRequired);
            }
            else if (CustomDialogWindow.Confirm(Window.GetWindow(this), Strings.Settings_Security_BackupCodesConfirm))
            {
                await CreateBackupCodesAsync();
            }
        }

        private async Task CreateBackupCodesAsync()
        {
            CreateBackupCodesButton.IsEnabled = false;

            try
            {
                BackupCodesData codesData = await _managementGateway.CreateBackupCodesAsync(
                    _session.SessionToken,
                    TwoFactorPasswordBox.Password);

                if (codesData.Code == BackupCodesResultCode.Created)
                {
                    ShowBackupCodes(codesData.Codes);
                }

                CustomDialogWindow.ShowMessage(Window.GetWindow(this), BackupCodesMessages.GetMessage(codesData.Code));
            }
            catch (GatewayException ex)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
            finally
            {
                CreateBackupCodesButton.IsEnabled = _isTwoFactorEnabled;
            }
        }

        private void ShowBackupCodes(string[] codes)
        {
            TwoFactorPasswordBox.Clear();
            BackupCodesTextBox.Text = string.Join(Environment.NewLine, codes);
            BackupCodesTextBox.Visibility = Visibility.Visible;
            ShowBackupCodeCount(codes.Length);
        }
    }
}
