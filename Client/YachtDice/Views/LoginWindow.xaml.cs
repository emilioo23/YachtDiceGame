using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using YachtDice.Actions;
using YachtDice.AuthenticationServiceReference;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.Composition;
using YachtDice.Drawings;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.Passkeys;
using YachtDice.RegistrationServiceReference;
using YachtDice.Resources;
using YachtDice.Utils;
using PasskeyAssertionData = YachtDice.TwoFactorManagementServiceReference.PasskeyAssertionData;
using PasskeyChallengeData = YachtDice.TwoFactorManagementServiceReference.PasskeyChallengeData;
using PasskeyStartResultCode = YachtDice.TwoFactorManagementServiceReference.PasskeyStartResultCode;
using TwoFactorLoginData = YachtDice.TwoFactorManagementServiceReference.LoginData;
using TwoFactorLoginResultCode = YachtDice.TwoFactorManagementServiceReference.LoginResultCode;

namespace YachtDice.Views
{
    /// <summary>
    /// Window where the player logs in or creates an account.
    /// </summary>
    public partial class LoginWindow : Window
    {
        private readonly AppLogger _logger;
        private readonly ClientServices _services;
        private readonly PlayerLogin _login;
        private readonly RegistrationGateway _registrationGateway;
        private readonly WindowsPasskeyAuthenticator _passkeys = new WindowsPasskeyAuthenticator();

        /// <summary>
        /// Initializes the login and registration window.
        /// </summary>
        /// <param name="services">Components that the windows share while the application is open.</param>
        /// <param name="login">Logs in the player with a password or a passkey.</param>
        /// <param name="registrationGateway">Connection to the service that creates the accounts.</param>
        public LoginWindow(ClientServices services, PlayerLogin login, RegistrationGateway registrationGateway)
        {
            InitializeComponent();
            _logger = new AppLogger(GetType());
            _services = services ?? throw new ArgumentNullException(nameof(services), LogMessages.NullServicesMessage);
            _login = login ?? throw new ArgumentNullException(nameof(login),
                LogMessages.NullDependencyMessage);
            _registrationGateway = registrationGateway ?? throw new ArgumentNullException(nameof(registrationGateway),
                LogMessages.NullDependencyMessage);
            LanguageSwitcherControl.ReopenWindowFunc = services.Windows.Create<LoginWindow>;
            ApplyFieldLimits();
            _ = WarmUpConnectionAsync();
        }

        private async Task WarmUpConnectionAsync()
        {
            try
            {
                await _login.WarmUpAsync();
            }
            catch (GatewayException)
            {
                _logger.Warning(LogMessages.WarmUpFailedLogMessage);
            }
        }

        private void ApplyFieldLimits()
        {
            LoginIdentifierTextBox.MaxLength = RegistrationLimits.EmailMaxLength;
            FirstNameTextBox.MaxLength = RegistrationLimits.NameMaxLength;
            LastNameTextBox.MaxLength = RegistrationLimits.NameMaxLength;
            UsernameTextBox.MaxLength = RegistrationLimits.UsernameMaxLength;
            RegisterEmailTextBox.MaxLength = RegistrationLimits.EmailMaxLength;
        }

        private void LoginTabButton_Click(object sender, RoutedEventArgs e)
        {
            ShowLoginPanel();
        }

        private void ShowLoginPanel()
        {
            LoginPanel.Visibility = Visibility.Visible;
            RegisterPanel.Visibility = Visibility.Collapsed;
            LoginTabButton.Style = (Style)FindResource(ThemeResourceKeys.ActiveTabStyleKey);
            RegisterTabButton.Style = (Style)FindResource(ThemeResourceKeys.InactiveTabStyleKey);
            PasskeyPanel.Visibility = Visibility.Visible;
            AuthSubmitButton.Content = Strings.Auth_ButtonLogin;
            LoginIdentifierTextBox.Focus();
        }

        private void RegisterTabButton_Click(object sender, RoutedEventArgs e)
        {
            LoginPanel.Visibility = Visibility.Collapsed;
            RegisterPanel.Visibility = Visibility.Visible;
            RegisterTabButton.Style = (Style)FindResource(ThemeResourceKeys.ActiveTabStyleKey);
            LoginTabButton.Style = (Style)FindResource(ThemeResourceKeys.InactiveTabStyleKey);
            PasskeyPanel.Visibility = Visibility.Collapsed;
            AuthSubmitButton.Content = Strings.Auth_ButtonCreateAccount;
            FirstNameTextBox.Focus();
        }

        private async void AuthSubmitButton_Click(object sender, RoutedEventArgs e)
        {
            AuthSubmitButton.IsEnabled = false;

            try
            {
                await GatewayCallRunner.RunAsync(this, _logger, SubmitAuthFormAsync);
            }
            finally
            {
                AuthSubmitButton.IsEnabled = true;
            }
        }

        private async Task SubmitAuthFormAsync()
        {
            bool isLogin = LoginPanel.Visibility == Visibility.Visible;

            if (isLogin)
            {
                await SubmitLoginAsync();
            }
            else
            {
                await SubmitRegistrationAsync();
            }
        }

        private async void PasskeyButton_Click(object sender, RoutedEventArgs e)
        {
            PasskeyButton.IsEnabled = false;

            try
            {
                await GatewayCallRunner.RunAsync(this, _logger, LoginWithPasskeyAsync);
            }
            finally
            {
                PasskeyButton.IsEnabled = true;
            }
        }

        private async Task LoginWithPasskeyAsync()
        {
            if (!_passkeys.IsAvailable())
            {
                CustomDialogWindow.ShowMessage(this, Strings.Passkey_ErrorUnavailable);
            }
            else
            {
                PasskeyChallengeData challenge = await _login.BeginPasskeyLoginAsync();

                if (challenge.Code == PasskeyStartResultCode.Created)
                {
                    await SendPasskeyAnswerAsync(challenge);
                }
                else
                {
                    CustomDialogWindow.ShowMessage(this, PasskeyMessages.GetStartMessage(challenge.Code));
                }
            }
        }

        private async Task SendPasskeyAnswerAsync(PasskeyChallengeData challenge)
        {
            PasskeyAssertionData assertion = await AskWindowsForAssertionAsync(challenge);

            if (assertion != null)
            {
                TwoFactorLoginData loginData = await _login.CompletePasskeyLoginAsync(assertion);

                if (loginData.Code == TwoFactorLoginResultCode.LoggedIn)
                {
                    var session = new PlayerSession(loginData.DisplayName, loginData.FirstName, _services)
                    {
                        SessionToken = loginData.SessionToken ?? string.Empty
                    };

                    WindowNavigator.OpenMenu(this, session);
                }
                else
                {
                    CustomDialogWindow.ShowMessage(this, PasskeyMessages.GetLoginMessage(loginData.Code));
                }
            }
        }

        private async Task<PasskeyAssertionData> AskWindowsForAssertionAsync(PasskeyChallengeData challenge)
        {
            IntPtr windowHandle = new WindowInteropHelper(this).Handle;
            PasskeyAssertionData assertion = null;

            try
            {
                assertion = await Task.Run(() => _passkeys.GetAssertion(windowHandle, challenge));

                if (assertion == null)
                {
                    CustomDialogWindow.ShowMessage(this, Strings.Passkey_LoginNotCompleted);
                }
            }
            catch (PasskeyException ex)
            {
                _logger.Error(ex, LogMessages.LoginPasskeyFailedLogMessage);
                CustomDialogWindow.ShowMessage(this, Strings.Passkey_ErrorWindows);
            }

            return assertion;
        }

        private async void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            var guestButton = (Button)sender;

            guestButton.IsEnabled = false;
            await GatewayCallRunner.RunAsync(this, _logger, EnterAsGuestAsync);
            guestButton.IsEnabled = true;
        }

        private async Task EnterAsGuestAsync()
        {
            await _login.WarmUpAsync();

            var session = new PlayerSession(Strings.Auth_GuestDisplayName, string.Empty, _services)
            {
                IsGuest = true
            };

            WindowNavigator.OpenMenu(this, session);
        }

        private void ForgotPasswordLink_Click(object sender, MouseButtonEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _services.Windows.Create<ForgotPasswordWindow>());
        }

        private static string GetRegisterMessage(RegisterResultCode resultCode)
        {
            string message;

            switch (resultCode)
            {
                case RegisterResultCode.MissingRequiredField:
                    message = Strings.Auth_ErrorRequiredFields;
                    break;
                case RegisterResultCode.FieldTooLong:
                    message = Strings.Auth_ErrorFieldTooLong;
                    break;
                case RegisterResultCode.InvalidEmail:
                    message = Strings.Auth_ErrorInvalidEmail;
                    break;
                case RegisterResultCode.InvalidUsername:
                    message = Strings.Auth_ErrorInvalidUsername;
                    break;
                case RegisterResultCode.InvalidName:
                    message = Strings.Auth_ErrorInvalidName;
                    break;
                case RegisterResultCode.WeakPassword:
                    message = Strings.Auth_ErrorWeakPassword;
                    break;
                default:
                    message = GetAccountConflictMessage(resultCode);
                    break;
            }

            return message;
        }

        private static string GetAccountConflictMessage(RegisterResultCode resultCode)
        {
            string message;

            switch (resultCode)
            {
                case RegisterResultCode.EmailAlreadyRegistered:
                    message = Strings.Dialogs_EmailRegistered;
                    break;
                case RegisterResultCode.UsernameAlreadyTaken:
                    message = Strings.Dialogs_UsernameTaken;
                    break;
                case RegisterResultCode.OffensiveUsername:
                    message = Strings.Auth_ErrorOffensiveUsername;
                    break;
                default:
                    message = Strings.Dialogs_UnexpectedError;
                    break;
            }

            return message;
        }

        private async Task SubmitLoginAsync()
        {
            var credentials = new LoginCredentials
            {
                Identifier = LoginIdentifierTextBox.Text.Trim(),
                Password = LoginPasswordBox.Password,
                CultureName = App.CurrentCultureCode
            };

            var fields = new[]
            {
                new RequiredField(AccountField.Identifier, credentials.Identifier),
                new RequiredField(AccountField.Password, credentials.Password)
            };
            AccountField emptyField = RequiredFieldFinder.FindFirstEmpty(fields);

            if (emptyField == AccountField.None)
            {
                await LoginAsync(credentials);
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, RequiredFieldMessages.GetMessage(emptyField));
            }
        }

        private async Task LoginAsync(LoginCredentials credentials)
        {
            LoginData loginData = await _login.LoginAsync(credentials);
            var session = new PlayerSession(loginData.DisplayName, loginData.FirstName, _services)
            {
                SessionToken = loginData.SessionToken ?? string.Empty
            };

            if (loginData.Code == LoginResultCode.VerificationCodeSent)
            {
                OpenVerificationWindow(loginData.Email, session, loginData.ChallengeId);
            }
            else if (loginData.Code == LoginResultCode.LoggedIn)
            {
                WindowNavigator.OpenMenu(this, session);
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, LoginResultMessages.GetMessage(loginData.Code));
            }
        }

        private async Task SubmitRegistrationAsync()
        {
            var newPlayer = new RegistrationServiceReference.Player
            {
                FirstName = FirstNameTextBox.Text.Trim(),
                LastName = LastNameTextBox.Text.Trim(),
                Username = UsernameTextBox.Text.Trim(),
                Email = RegisterEmailTextBox.Text.Trim(),
                Password = RegisterPasswordBox.Password,
                CultureName = App.CurrentCultureCode
            };

            var fields = new[]
            {
                new RequiredField(AccountField.FirstName, newPlayer.FirstName),
                new RequiredField(AccountField.LastName, newPlayer.LastName),
                new RequiredField(AccountField.Username, newPlayer.Username),
                new RequiredField(AccountField.Email, newPlayer.Email),
                new RequiredField(AccountField.Password, newPlayer.Password)
            };
            AccountField emptyField = RequiredFieldFinder.FindFirstEmpty(fields);

            if (emptyField == AccountField.None)
            {
                await RegisterAsync(newPlayer);
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, RequiredFieldMessages.GetMessage(emptyField));
            }
        }

        private async Task RegisterAsync(RegistrationServiceReference.Player newPlayer)
        {
            RegistrationData registration = await _registrationGateway.RegisterPlayerAsync(newPlayer);

            if (registration.Code == RegisterResultCode.Success)
            {
                OpenRegistrationVerificationWindow(newPlayer, registration.ChallengeId);
            }
            else if (registration.Code == RegisterResultCode.CodeSendFailed)
            {
                CustomDialogWindow.ShowMessage(this, Strings.Auth_RegisteredCodeNotSent);
                OpenRegistrationVerificationWindow(newPlayer, registration.ChallengeId);
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, GetRegisterMessage(registration.Code));
            }
        }

        private void OpenRegistrationVerificationWindow(
            RegistrationServiceReference.Player newPlayer,
            string challengeId)
        {
            var session = new PlayerSession(newPlayer.Username, newPlayer.FirstName, _services);
            var challenge = new VerificationChallenge
            {
                Email = newPlayer.Email,
                Session = session,
                ChallengeId = challengeId,
                IsRegistration = true
            };

            WindowNavigator.SwitchTo(
                this,
                _services.Windows.Create<TwoFactorWindow, VerificationChallenge>(challenge));
        }

        private void OpenVerificationWindow(string email, PlayerSession session, string challengeId)
        {
            var challenge = new VerificationChallenge
            {
                Email = email,
                Session = session,
                ChallengeId = challengeId,
                IsActivation = false
            };

            WindowNavigator.SwitchTo(
                this,
                _services.Windows.Create<TwoFactorWindow, VerificationChallenge>(challenge));
        }
    }
}