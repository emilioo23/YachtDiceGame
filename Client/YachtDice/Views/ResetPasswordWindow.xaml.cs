using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using YachtDice.Actions;
using YachtDice.AuthenticationServiceReference;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.Composition;
using YachtDice.Gateway;
using YachtDice.Navigation;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Window where the player types the recovery code received by email and chooses the new password.
    /// </summary>
    public partial class ResetPasswordWindow : Window
    {
        private readonly string _email;
        private readonly AppLogger _logger;
        private readonly ClientServices _services;
        private readonly PasswordRecoveryGateway _gateway;

        /// <summary>
        /// Initializes the window for the account that asked for the recovery code.
        /// </summary>
        /// <param name="email">Email of the account to recover.</param>
        /// <param name="services">Components that the windows share while the application is open.</param>
        /// <param name="gateway">Connection to the service that recovers the passwords.</param>
        public ResetPasswordWindow(string email, ClientServices services, PasswordRecoveryGateway gateway)
        {
            InitializeComponent();
            _email = email ?? throw new ArgumentNullException(nameof(email), LogMessages.NullEmailMessage);
            _logger = new AppLogger(GetType());
            _services = services ?? throw new ArgumentNullException(nameof(services), LogMessages.NullServicesMessage);
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway),
                LogMessages.NullDependencyMessage);
            EmailTextBlock.Text = email;
            CodeTextBox.MaxLength = ResetPasswordValidator.CodeLength;
            LanguageSwitcherControl.ReopenWindowFunc =
                () => services.Windows.Create<ResetPasswordWindow, string>(email);
            CodeTextBox.Focus();
        }

        private static string GetInputMessage(ResetPasswordStatus status)
        {
            string message;

            switch (status)
            {
                case ResetPasswordStatus.IncompleteCode:
                    message = Strings.ResetPassword_ErrorIncompleteCode;
                    break;
                case ResetPasswordStatus.EmptyPassword:
                    message = Strings.ResetPassword_ErrorEmptyPassword;
                    break;
                case ResetPasswordStatus.PasswordsDoNotMatch:
                    message = Strings.ResetPassword_ErrorPasswordsDoNotMatch;
                    break;
                default:
                    message = Strings.Dialogs_UnexpectedError;
                    break;
            }

            return message;
        }

        private static string GetResultMessage(PasswordResetResultCode resultCode)
        {
            string message;

            switch (resultCode)
            {
                case PasswordResetResultCode.MissingRequiredField:
                    message = Strings.Auth_ErrorRequiredFields;
                    break;
                case PasswordResetResultCode.IncorrectCode:
                    message = Strings.ResetPassword_ErrorIncorrectCode;
                    break;
                case PasswordResetResultCode.CodeExpired:
                    message = Strings.ResetPassword_ErrorCodeExpired;
                    break;
                case PasswordResetResultCode.TooManyAttempts:
                    message = Strings.ResetPassword_ErrorTooManyAttempts;
                    break;
                case PasswordResetResultCode.WeakPassword:
                    message = Strings.Auth_ErrorWeakPassword;
                    break;
                case PasswordResetResultCode.PasswordUsedBefore:
                    message = Strings.ResetPassword_ErrorPasswordUsedBefore;
                    break;
                default:
                    message = Strings.Dialogs_UnexpectedError;
                    break;
            }

            return message;
        }

        private void CodeTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private async void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            ChangePasswordButton.IsEnabled = false;
            await GatewayCallRunner.RunAsync(this, _logger, ChangePasswordAsync);
            ChangePasswordButton.IsEnabled = true;
        }

        private async void ResendLink_Click(object sender, MouseButtonEventArgs e)
        {
            await GatewayCallRunner.RunAsync(this, _logger, ResendCodeAsync);
        }

        private void BackToLoginLink_Click(object sender, MouseButtonEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _services.Windows.Create<LoginWindow>());
        }

        private async Task ChangePasswordAsync()
        {
            ResetPasswordStatus inputStatus = ResetPasswordValidator.Validate(
                CodeTextBox.Text.Trim(),
                NewPasswordBox.Password,
                ConfirmPasswordBox.Password);

            if (inputStatus == ResetPasswordStatus.Valid)
            {
                await SendNewPasswordAsync();
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, GetInputMessage(inputStatus));
            }
        }

        private async Task SendNewPasswordAsync()
        {
            var resetData = new PasswordResetData
            {
                Email = _email,
                Code = CodeTextBox.Text.Trim(),
                NewPassword = NewPasswordBox.Password
            };

            PasswordResetResultCode result = await _gateway.ConfirmPasswordResetAsync(resetData);

            if (result == PasswordResetResultCode.PasswordChanged)
            {
                CustomDialogWindow.ShowMessage(this, Strings.ResetPassword_SuccessMessage);
                WindowNavigator.SwitchTo(this, _services.Windows.Create<LoginWindow>());
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, GetResultMessage(result));
            }
        }

        private async Task ResendCodeAsync()
        {
            PasswordResetRequestResultCode result =
                await _gateway.RequestPasswordResetAsync(_email, App.CurrentCultureCode);
            string message = Strings.ForgotPassword_CodeSentMessage;

            if (result != PasswordResetRequestResultCode.CodeSent)
            {
                message = Strings.ForgotPassword_ErrorSendFailed;
            }

            CustomDialogWindow.ShowMessage(this, message);
        }
    }
}
