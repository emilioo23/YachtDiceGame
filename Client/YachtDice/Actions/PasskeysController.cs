using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Interop;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Passkeys;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;
using YachtDice.Utils;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Registers, lists and removes the passkeys of the player from the settings.
    /// </summary>
    public sealed class PasskeysController : PanelController<PasskeysPanel>
    {
        private readonly PasskeyManagementGateway _passkeyGateway;
        private readonly WindowsPasskeyAuthenticator _authenticator = new WindowsPasskeyAuthenticator();
        private readonly AppLogger _logger = new AppLogger(typeof(PasskeysController));

        /// <summary>
        /// Initializes the controller without a panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="passkeyGateway">Connection to the passkeys of the player.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PasskeysController(PlayerSession session, PasskeyManagementGateway passkeyGateway)
            : base(session)
        {
            _passkeyGateway = passkeyGateway ?? throw new ArgumentNullException(nameof(passkeyGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Asks the server for the passkeys of the player and shows them.
        /// </summary>
        /// <returns>A task that finishes when the passkeys are shown.</returns>
        public Task LoadAsync()
        {
            return RunAsync(ShowPasskeysAsync);
        }

        /// <summary>
        /// Subscribes to the events of the panel.
        /// </summary>
        protected override void SubscribeToPanel()
        {
            Panel.AddRequested += HandleAddRequested;
            Panel.RemoveRequested += HandleRemoveRequested;
        }

        private static PasskeyRow ToPasskeyRow(PasskeyInfoData passkey)
        {
            var passkeyRow = new PasskeyRow { Id = passkey.Id, Name = passkey.Name };

            return passkeyRow;
        }

        private async Task ShowPasskeysAsync()
        {
            PasskeyInfoData[] passkeys = await _passkeyGateway.ListPasskeysAsync(Session.SessionToken);

            Panel.ShowPasskeys(passkeys.Select(ToPasskeyRow).ToList(), _authenticator.IsAvailable());
        }

        private void HandleRemoveRequested()
        {
            bool isReady = Panel.HasSelection && !string.IsNullOrEmpty(Panel.Password);

            if (!isReady)
            {
                ShowMessage(Strings.Settings_Security_RemovePasskeyPasswordRequired);
            }
            else if (Confirm(Strings.Settings_Security_RemovePasskeyConfirm))
            {
                _ = RunRemovalAsync();
            }
        }

        private async Task RunRemovalAsync()
        {
            Panel.SetRemoving(true);
            await RunAsync(RemoveSelectedPasskeyAsync);
            Panel.SetRemoving(false);
        }

        private async Task RemoveSelectedPasskeyAsync()
        {
            PasskeyRemovalResultCode result = await _passkeyGateway.RemovePasskeyAsync(
                Session.SessionToken,
                Panel.SelectedPasskeyId,
                Panel.Password);

            Panel.ClearPassword();
            ShowMessage(PasskeyMessages.GetRemovalMessage(result));
            await ShowPasskeysAsync();
        }

        private void HandleAddRequested()
        {
            _ = AddPasskeyAsync();
        }

        private async Task AddPasskeyAsync()
        {
            Panel.SetAdding(true);
            await RunAsync(RegisterPasskeyAsync);
            Panel.SetAdding(false);
        }

        private async Task RegisterPasskeyAsync()
        {
            PasskeyChallengeData challenge =
                await _passkeyGateway.BeginPasskeyRegistrationAsync(Session.SessionToken);

            if (challenge.Code == PasskeyStartResultCode.Created)
            {
                await SendNewPasskeyAsync(challenge);
            }
            else
            {
                ShowMessage(PasskeyMessages.GetStartMessage(challenge.Code));
            }
        }

        private async Task SendNewPasskeyAsync(PasskeyChallengeData challenge)
        {
            PasskeyAttestationData attestation = await AskWindowsForPasskeyAsync(challenge);

            if (attestation != null)
            {
                PasskeyRegistrationResultCode result =
                    await _passkeyGateway.CompletePasskeyRegistrationAsync(Session.SessionToken, attestation);

                ShowMessage(PasskeyMessages.GetRegistrationMessage(result));
                await ShowPasskeysAsync();
            }
        }

        private async Task<PasskeyAttestationData> AskWindowsForPasskeyAsync(PasskeyChallengeData challenge)
        {
            IntPtr windowHandle = new WindowInteropHelper(OwnerWindow).Handle;
            PasskeyAttestationData attestation = null;

            try
            {
                attestation = await Task.Run(() => _authenticator.CreateCredential(windowHandle, challenge));
            }
            catch (PasskeyException ex)
            {
                _logger.Error(ex, LogMessages.SettingsPasskeyFailedLogMessage);
                ShowMessage(Strings.Passkey_ErrorWindows);
            }

            return attestation;
        }
    }
}
