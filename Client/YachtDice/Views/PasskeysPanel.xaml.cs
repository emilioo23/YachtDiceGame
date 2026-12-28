using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using YachtDice.Actions;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Passkeys;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings that registers, lists and removes the passkeys of the player.
    /// </summary>
    public partial class PasskeysPanel : UserControl
    {
        private const int NoSelection = -1;
        private const int FirstItem = 0;
        private const int SinglePasskey = 1;

        private readonly PlayerSession _session;
        private readonly PasskeyManagementGateway _passkeyGateway;
        private readonly WindowsPasskeyAuthenticator _passkeys = new WindowsPasskeyAuthenticator();
        private readonly AppLogger _logger = new AppLogger(typeof(PasskeysPanel));

        /// <summary>
        /// Initializes the panel without data.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="passkeyGateway">Connection to the passkeys of the player.</param>
        public PasskeysPanel(PlayerSession session, PasskeyManagementGateway passkeyGateway)
        {
            InitializeComponent();
            PasskeyPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _passkeyGateway = passkeyGateway ?? throw new ArgumentNullException(nameof(passkeyGateway),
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
                ShowPasskeys(await _passkeyGateway.ListPasskeysAsync(_session.SessionToken));
            }
            catch (GatewayException ex)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), GatewayErrorMessages.GetMessage(ex.ErrorCode));
            }
        }

        private void ShowPasskeys(PasskeyInfoData[] passkeys)
        {
            bool isAvailable = _passkeys.IsAvailable();
            bool hasPasskeys = passkeys.Length > 0;
            string statusText = Strings.Passkey_ErrorUnavailable;

            if (isAvailable)
            {
                statusText = BuildPasskeysCountText(passkeys.Length);
            }

            PasskeysStatusTextBlock.Text = statusText;
            AddPasskeyButton.IsEnabled = isAvailable;
            PasskeysComboBox.ItemsSource = passkeys;
            PasskeysComboBox.SelectedIndex = hasPasskeys ? FirstItem : NoSelection;
            RemovePasskeyButton.IsEnabled = hasPasskeys;
        }

        private static string BuildPasskeysCountText(int passkeysCount)
        {
            string countText = Strings.Settings_Security_PasskeysCountSingle;

            if (passkeysCount != SinglePasskey)
            {
                countText = string.Format(Strings.Settings_Security_PasskeysCount, passkeysCount);
            }

            return countText;
        }

        private async void RemovePasskeyButton_Click(object sender, RoutedEventArgs e)
        {
            bool isReady = PasskeysComboBox.SelectedValue != null
                && !string.IsNullOrEmpty(PasskeyPasswordBox.Password);

            if (!isReady)
            {
                CustomDialogWindow.ShowMessage(
                    Window.GetWindow(this),
                    Strings.Settings_Security_RemovePasskeyPasswordRequired);
            }
            else if (CustomDialogWindow.Confirm(Window.GetWindow(this), Strings.Settings_Security_RemovePasskeyConfirm))
            {
                RemovePasskeyButton.IsEnabled = false;

                try
                {
                    await GatewayCallRunner.RunAsync(Window.GetWindow(this), _logger, RemoveSelectedPasskeyAsync);
                }
                finally
                {
                    RemovePasskeyButton.IsEnabled = PasskeysComboBox.Items.Count > 0;
                }
            }
        }

        private async Task RemoveSelectedPasskeyAsync()
        {
            PasskeyRemovalResultCode result = await _passkeyGateway.RemovePasskeyAsync(
                _session.SessionToken,
                (int)PasskeysComboBox.SelectedValue,
                PasskeyPasswordBox.Password);

            PasskeyPasswordBox.Clear();
            CustomDialogWindow.ShowMessage(Window.GetWindow(this), PasskeyMessages.GetRemovalMessage(result));
            ShowPasskeys(await _passkeyGateway.ListPasskeysAsync(_session.SessionToken));
        }

        private async void AddPasskeyButton_Click(object sender, RoutedEventArgs e)
        {
            AddPasskeyButton.IsEnabled = false;

            try
            {
                await GatewayCallRunner.RunAsync(Window.GetWindow(this), _logger, RegisterPasskeyAsync);
            }
            finally
            {
                AddPasskeyButton.IsEnabled = true;
            }
        }

        private async Task RegisterPasskeyAsync()
        {
            PasskeyChallengeData challenge =
                await _passkeyGateway.BeginPasskeyRegistrationAsync(_session.SessionToken);

            if (challenge.Code == PasskeyStartResultCode.Created)
            {
                await SendNewPasskeyAsync(challenge);
            }
            else
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), PasskeyMessages.GetStartMessage(challenge.Code));
            }
        }

        private async Task SendNewPasskeyAsync(PasskeyChallengeData challenge)
        {
            PasskeyAttestationData attestation = await AskWindowsForPasskeyAsync(challenge);

            if (attestation != null)
            {
                PasskeyRegistrationResultCode result =
                    await _passkeyGateway.CompletePasskeyRegistrationAsync(_session.SessionToken, attestation);

                CustomDialogWindow.ShowMessage(Window.GetWindow(this), PasskeyMessages.GetRegistrationMessage(result));
                ShowPasskeys(await _passkeyGateway.ListPasskeysAsync(_session.SessionToken));
            }
        }

        private async Task<PasskeyAttestationData> AskWindowsForPasskeyAsync(PasskeyChallengeData challenge)
        {
            IntPtr windowHandle = new WindowInteropHelper(Window.GetWindow(this)).Handle;
            PasskeyAttestationData attestation = null;

            try
            {
                attestation = await Task.Run(() => _passkeys.CreateCredential(windowHandle, challenge));
            }
            catch (PasskeyException ex)
            {
                _logger.Error(ex, LogMessages.SettingsPasskeyFailedLogMessage);
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Passkey_ErrorWindows);
            }

            return attestation;
        }
    }
}
