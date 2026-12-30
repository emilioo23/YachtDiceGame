using System;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Authentication;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings where the player asks to delete the account.
    /// </summary>
    public partial class DeleteAccountPanel : UserControl
    {
        /// <summary>
        /// Initializes the panel.
        /// </summary>
        public DeleteAccountPanel()
        {
            InitializeComponent();
            DeleteAccountPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
        }

        /// <summary>
        /// Occurs when the player asks to delete the account.
        /// </summary>
        public event Action DeletionRequested;

        /// <summary>
        /// Gets the password that the player wrote to delete the account.
        /// </summary>
        public string Password
        {
            get { return DeleteAccountPasswordBox.Password; }
        }

        /// <summary>
        /// Stops the player from asking again while the account is being deleted.
        /// </summary>
        /// <param name="isDeleting">True while the account is being deleted.</param>
        public void SetDeleting(bool isDeleting)
        {
            DeleteAccountButton.IsEnabled = !isDeleting;
        }

        private void DeleteAccountButton_Click(object sender, RoutedEventArgs e)
        {
            DeletionRequested?.Invoke();
        }
    }
}
