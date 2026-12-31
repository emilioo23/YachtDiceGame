using System;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.TwoFactorManagementServiceReference;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Changes the password of the player from the settings and tells when it changed last.
    /// </summary>
    public sealed class PasswordController : PanelController<PasswordPanel>
    {
        private readonly AccountSecurityGateway _securityGateway;

        /// <summary>
        /// Initializes the controller without a panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="securityGateway">Connection to the password of the account.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public PasswordController(PlayerSession session, AccountSecurityGateway securityGateway)
            : base(session)
        {
            _securityGateway = securityGateway ?? throw new ArgumentNullException(nameof(securityGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Asks the server when the password changed last and shows it.
        /// </summary>
        /// <returns>A task that finishes when the data is shown.</returns>
        public Task LoadAsync()
        {
            return RunAsync(ShowSummaryAsync);
        }

        /// <summary>
        /// Subscribes to the events of the panel.
        /// </summary>
        protected override void SubscribeToPanel()
        {
            Panel.SaveRequested += HandleSaveRequested;
        }

        private async Task ShowSummaryAsync()
        {
            SecuritySummary summary = await _securityGateway.GetSecuritySummaryAsync(Session.SessionToken);

            Panel.ShowSummary(
                SecuritySummaryTexts.DescribePasswordChange(summary),
                SecuritySummaryTexts.DescribeLock(summary));
        }

        private void HandleSaveRequested()
        {
            _ = SavePasswordAsync();
        }

        private async Task SavePasswordAsync()
        {
            Panel.SetSaving(true);
            await RunAsync(ChangePasswordAsync);
            Panel.SetSaving(false);
        }

        private async Task ChangePasswordAsync()
        {
            PasswordChangeStatus inputStatus = PasswordChangeValidator.Validate(
                Panel.CurrentPassword,
                Panel.NewPassword,
                Panel.PasswordConfirmation);

            if (inputStatus == PasswordChangeStatus.Valid)
            {
                await SendPasswordChangeAsync();
            }
            else
            {
                ShowMessage(PasswordInputMessages.GetMessage(inputStatus));
            }
        }

        private async Task SendPasswordChangeAsync()
        {
            var passwordChange = new PasswordChange
            {
                CurrentPassword = Panel.CurrentPassword,
                NewPassword = Panel.NewPassword
            };

            PasswordChangeResultCode result =
                await _securityGateway.ChangePasswordAsync(Session.SessionToken, passwordChange);

            if (result == PasswordChangeResultCode.Success)
            {
                Panel.CloseForm();
                await LoadAsync();
            }

            ShowMessage(PasswordChangeMessages.GetMessage(result));
        }
    }
}
