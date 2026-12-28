using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Actions;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings that deletes the account of the player.
    /// </summary>
    public partial class DeleteAccountPanel : UserControl
    {
        private readonly PlayerSession _session;
        private readonly AccountGateway _accountGateway;
        private readonly AppLogger _logger = new AppLogger(typeof(DeleteAccountPanel));

        /// <summary>
        /// Initializes the panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="accountGateway">Connection to the account of the player.</param>
        public DeleteAccountPanel(PlayerSession session, AccountGateway accountGateway)
        {
            InitializeComponent();
            DeleteAccountPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _accountGateway = accountGateway ?? throw new ArgumentNullException(nameof(accountGateway),
                LogMessages.NullDependencyMessage);
        }

        private async void DeleteAccountButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(DeleteAccountPasswordBox.Password))
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Settings_DeleteAccount_PasswordRequired);
            }
            else if (HasConfirmedDeletion())
            {
                var deleteAccountButton = (Button)sender;

                deleteAccountButton.IsEnabled = false;
                await GatewayCallRunner.RunAsync(Window.GetWindow(this), _logger, DeleteAccountAsync);
                deleteAccountButton.IsEnabled = true;
            }
        }

        private bool HasConfirmedDeletion()
        {
            Window ownerWindow = Window.GetWindow(this);

            return CustomDialogWindow.Confirm(ownerWindow, Strings.Settings_DeleteAccount_FirstConfirmation)
                && CustomDialogWindow.Confirm(ownerWindow, Strings.Settings_DeleteAccount_FinalConfirmation);
        }

        private async Task DeleteAccountAsync()
        {
            AccountDeletionResultCode result =
                await _accountGateway.DeleteAccountAsync(_session.SessionToken, DeleteAccountPasswordBox.Password);

            if (result == AccountDeletionResultCode.Success)
            {
                await Task.Run(() => _session.Presence.Disconnect());

                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Settings_DeleteAccount_DoneMessage);
                WindowNavigator.SwitchTo(Window.GetWindow(this), _session.Services.Windows.Create<LoginWindow>());
            }
            else if (result == AccountDeletionResultCode.WrongPassword)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Settings_DeleteAccount_WrongPassword);
            }
            else
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Settings_DeleteAccount_Error);
            }
        }
    }
}
