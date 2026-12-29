using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Actions;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings that changes the password and shows when it changed last.
    /// </summary>
    public partial class PasswordPanel : UserControl
    {
        private readonly PlayerSession _session;
        private readonly AccountSecurityGateway _securityGateway;
        private readonly AppLogger _logger = new AppLogger(typeof(PasswordPanel));

        /// <summary>
        /// Initializes the panel without data.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="securityGateway">Connection to the password of the account.</param>
        public PasswordPanel(PlayerSession session, AccountSecurityGateway securityGateway)
        {
            InitializeComponent();
            CurrentPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
            NewPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
            ConfirmNewPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _securityGateway = securityGateway ?? throw new ArgumentNullException(nameof(securityGateway),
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
                SecuritySummary summary = await _securityGateway.GetSecuritySummaryAsync(_session.SessionToken);
                string lockNotice = SecuritySummaryTexts.DescribeLock(summary);

                PasswordChangeTextBlock.Text = SecuritySummaryTexts.DescribePasswordChange(summary);
                LockNoticeTextBlock.Text = lockNotice;
                LockNoticeTextBlock.Visibility = lockNotice.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            }
            catch (GatewayException ex)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
        }

        private void ChangePasswordToggleButton_Click(object sender, RoutedEventArgs e)
        {
            bool shouldShow = ChangePasswordPanel.Visibility != Visibility.Visible;

            CurrentPasswordBox.Clear();
            NewPasswordBox.Clear();
            ConfirmNewPasswordBox.Clear();
            ChangePasswordPanel.Visibility = shouldShow ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void SavePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            SavePasswordButton.IsEnabled = false;
            await GatewayCallRunner.RunAsync(Window.GetWindow(this), _logger, ChangePasswordAsync);
            SavePasswordButton.IsEnabled = true;
        }

        private async Task ChangePasswordAsync()
        {
            PasswordChangeStatus inputStatus = PasswordChangeValidator.Validate(
                CurrentPasswordBox.Password,
                NewPasswordBox.Password,
                ConfirmNewPasswordBox.Password);

            if (inputStatus == PasswordChangeStatus.Valid)
            {
                await SendPasswordChangeAsync();
            }
            else
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), GetPasswordInputMessage(inputStatus));
            }
        }

        private async Task SendPasswordChangeAsync()
        {
            var change = new PasswordChange
            {
                CurrentPassword = CurrentPasswordBox.Password,
                NewPassword = NewPasswordBox.Password
            };

            PasswordChangeResultCode result =
                await _securityGateway.ChangePasswordAsync(_session.SessionToken, change);

            CustomDialogWindow.ShowMessage(Window.GetWindow(this), PasswordChangeMessages.GetMessage(result));

            if (result == PasswordChangeResultCode.Success)
            {
                ChangePasswordToggleButton_Click(ChangePasswordToggleButton, new RoutedEventArgs());
            }
        }

        private static string GetPasswordInputMessage(PasswordChangeStatus status)
        {
            string message;

            switch (status)
            {
                case PasswordChangeStatus.EmptyCurrentPassword:
                    message = Strings.Settings_Password_ErrorEmptyCurrent;
                    break;
                case PasswordChangeStatus.EmptyNewPassword:
                    message = Strings.ResetPassword_ErrorEmptyPassword;
                    break;
                case PasswordChangeStatus.PasswordsDoNotMatch:
                    message = Strings.ResetPassword_ErrorPasswordsDoNotMatch;
                    break;
                default:
                    message = Strings.Dialogs_UnexpectedError;
                    break;
            }

            return message;
        }
    }
}
