using System;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Deletes the account of the player from the settings.
    /// </summary>
    public sealed class DeleteAccountController : PanelController<DeleteAccountPanel>
    {
        private readonly AccountGateway _accountGateway;

        /// <summary>
        /// Initializes the controller without a panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="accountGateway">Connection to the account of the player.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public DeleteAccountController(PlayerSession session, AccountGateway accountGateway)
            : base(session)
        {
            _accountGateway = accountGateway ?? throw new ArgumentNullException(nameof(accountGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Subscribes to the events of the panel.
        /// </summary>
        protected override void SubscribeToPanel()
        {
            Panel.DeletionRequested += HandleDeletionRequested;
        }

        private void HandleDeletionRequested()
        {
            if (string.IsNullOrEmpty(Panel.Password))
            {
                ShowMessage(Strings.Settings_DeleteAccount_PasswordRequired);
            }
            else if (ConfirmDeletion())
            {
                _ = RunDeletionAsync();
            }
        }

        private bool ConfirmDeletion()
        {
            return Confirm(Strings.Settings_DeleteAccount_FirstConfirmation)
                && Confirm(Strings.Settings_DeleteAccount_FinalConfirmation);
        }

        private async Task RunDeletionAsync()
        {
            Panel.SetDeleting(true);
            await RunAsync(DeleteAccountAsync);
            Panel.SetDeleting(false);
        }

        private async Task DeleteAccountAsync()
        {
            AccountDeletionResultCode result =
                await _accountGateway.DeleteAccountAsync(Session.SessionToken, Panel.Password);

            if (result == AccountDeletionResultCode.Success)
            {
                await Task.Run(() => Session.Presence.Disconnect());

                ShowMessage(Strings.Settings_DeleteAccount_DoneMessage);
                WindowNavigator.OpenLogin(OwnerWindow, Session.Services);
            }
            else if (result == AccountDeletionResultCode.WrongPassword)
            {
                ShowMessage(Strings.Settings_DeleteAccount_WrongPassword);
            }
            else
            {
                ShowMessage(Strings.Settings_DeleteAccount_Error);
            }
        }
    }
}
