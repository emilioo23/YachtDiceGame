using System;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Turns the two-step verification on or off from the settings and creates the backup codes.
    /// </summary>
    public sealed class TwoFactorController : PanelController<TwoFactorPanel>
    {
        private readonly TwoFactorManagementGateway _managementGateway;
        private readonly TwoFactorActivationGateway _activationGateway;

        /// <summary>
        /// Initializes the controller without a panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="managementGateway">Connection to the state of the verification.</param>
        /// <param name="activationGateway">Connection to the steps that turn it on.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public TwoFactorController(
            PlayerSession session,
            TwoFactorManagementGateway managementGateway,
            TwoFactorActivationGateway activationGateway)
            : base(session)
        {
            _managementGateway = managementGateway ?? throw new ArgumentNullException(nameof(managementGateway),
                LogMessages.NullDependencyMessage);
            _activationGateway = activationGateway ?? throw new ArgumentNullException(nameof(activationGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Asks the server whether the verification is on and shows it.
        /// </summary>
        /// <returns>A task that finishes when the data is shown.</returns>
        public Task LoadAsync()
        {
            return RunAsync(ShowStateAsync);
        }

        /// <summary>
        /// Subscribes to the events of the panel.
        /// </summary>
        protected override void SubscribeToPanel()
        {
            Panel.ChangeRequested += HandleChangeRequested;
            Panel.BackupCodesRequested += HandleBackupCodesRequested;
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

        private async Task ShowStateAsync()
        {
            bool isEnabled = await _managementGateway.IsTwoFactorEnabledAsync(Session.SessionToken);
            Panel.ShowState(isEnabled);

            if (isEnabled)
            {
                Panel.ShowBackupCodeCount(await _managementGateway.CountBackupCodesAsync(Session.SessionToken));
            }
        }

        private void HandleChangeRequested()
        {
            _ = ChangeStateAsync();
        }

        private async Task ChangeStateAsync()
        {
            Func<Task> changeState = StartActivationAsync;

            if (Panel.IsTwoFactorEnabled)
            {
                changeState = DisableTwoFactorAsync;
            }

            Panel.SetChanging(true);
            await RunAsync(changeState);
            Panel.SetChanging(false);
        }

        private async Task StartActivationAsync()
        {
            TwoFactorActivationData activationData = await _activationGateway.StartTwoFactorActivationAsync(
                Session.SessionToken,
                App.CurrentCultureCode);

            if (activationData.Code == TwoFactorActivationResultCode.CodeSent)
            {
                OpenVerification(activationData);
            }
            else if (activationData.Code == TwoFactorActivationResultCode.AlreadyEnabled)
            {
                Panel.ShowState(true);
            }
            else
            {
                ShowMessage(GetActivationMessage(activationData.Code));
            }
        }

        private void OpenVerification(TwoFactorActivationData activationData)
        {
            var challenge = new VerificationChallenge
            {
                Email = activationData.MaskedEmail,
                Session = Session,
                ChallengeId = activationData.ChallengeId,
                IsActivation = true
            };

            WindowNavigator.SwitchTo(
                OwnerWindow,
                Session.Services.Windows.Create<TwoFactorWindow, VerificationChallenge>(challenge));
        }

        private async Task DisableTwoFactorAsync()
        {
            TwoFactorChangeResultCode result = await _managementGateway.DisableTwoFactorAsync(
                Session.SessionToken,
                Panel.Password);

            if (result == TwoFactorChangeResultCode.Success)
            {
                Panel.ClearPassword();
                Panel.ShowState(false);
                ShowMessage(Strings.Settings_Security_TwoFactorDisabledMessage);
            }
            else if (result == TwoFactorChangeResultCode.InvalidPassword)
            {
                ShowMessage(Strings.Dialogs_InvalidCredentials);
            }
            else
            {
                ShowMessage(Strings.Settings_Security_TwoFactorUnavailableMessage);
            }
        }

        private void HandleBackupCodesRequested()
        {
            if (string.IsNullOrEmpty(Panel.Password))
            {
                ShowMessage(Strings.Settings_Security_BackupCodesPasswordRequired);
            }
            else if (Confirm(Strings.Settings_Security_BackupCodesConfirm))
            {
                _ = RunBackupCodesCreationAsync();
            }
        }

        private async Task RunBackupCodesCreationAsync()
        {
            Panel.SetCreatingCodes(true);
            await RunAsync(CreateBackupCodesAsync);
            Panel.SetCreatingCodes(false);
        }

        private async Task CreateBackupCodesAsync()
        {
            BackupCodesData codesData = await _managementGateway.CreateBackupCodesAsync(
                Session.SessionToken,
                Panel.Password);

            if (codesData.Code == BackupCodesResultCode.Created)
            {
                Panel.ClearPassword();
                Panel.ShowBackupCodes(codesData.Codes);
            }

            ShowMessage(BackupCodesMessages.GetMessage(codesData.Code));
        }
    }
}
