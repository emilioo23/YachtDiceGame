using System;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Authentication;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings where the player writes a new password and sees when it changed last.
    /// </summary>
    public partial class PasswordPanel : UserControl
    {
        /// <summary>
        /// Initializes the panel without data.
        /// </summary>
        public PasswordPanel()
        {
            InitializeComponent();
            CurrentPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
            NewPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
            ConfirmNewPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
        }

        /// <summary>
        /// Occurs when the player asks to save the new password.
        /// </summary>
        public event Action SaveRequested;

        /// <summary>
        /// Gets the password that the player says to have now.
        /// </summary>
        public string CurrentPassword
        {
            get { return CurrentPasswordBox.Password; }
        }

        /// <summary>
        /// Gets the password that the player wants to have.
        /// </summary>
        public string NewPassword
        {
            get { return NewPasswordBox.Password; }
        }

        /// <summary>
        /// Gets the new password that the player wrote again.
        /// </summary>
        public string PasswordConfirmation
        {
            get { return ConfirmNewPasswordBox.Password; }
        }

        /// <summary>
        /// Shows when the password changed last and whether the account was locked.
        /// </summary>
        /// <param name="passwordChangeText">Text with the date of the last change.</param>
        /// <param name="lockNotice">Notice about the lock, or an empty text if there is none.</param>
        public void ShowSummary(string passwordChangeText, string lockNotice)
        {
            bool hasLockNotice = !string.IsNullOrEmpty(lockNotice);

            PasswordChangeTextBlock.Text = passwordChangeText;
            LockNoticeTextBlock.Text = lockNotice;
            LockNoticeTextBlock.Visibility = hasLockNotice ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Stops the player from saving again while the password is being saved.
        /// </summary>
        /// <param name="isSaving">True while the password is being saved.</param>
        public void SetSaving(bool isSaving)
        {
            SavePasswordButton.IsEnabled = !isSaving;
        }

        /// <summary>
        /// Clears the passwords and hides the form.
        /// </summary>
        public void CloseForm()
        {
            ClearPasswords();
            ChangePasswordPanel.Visibility = Visibility.Collapsed;
        }

        private void ClearPasswords()
        {
            CurrentPasswordBox.Clear();
            NewPasswordBox.Clear();
            ConfirmNewPasswordBox.Clear();
        }

        private void ChangePasswordToggleButton_Click(object sender, RoutedEventArgs e)
        {
            bool shouldShow = ChangePasswordPanel.Visibility != Visibility.Visible;

            ClearPasswords();
            ChangePasswordPanel.Visibility = shouldShow ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SavePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            SaveRequested?.Invoke();
        }
    }
}
