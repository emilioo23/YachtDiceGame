using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings that shows whether the two-step verification is on and the backup codes.
    /// </summary>
    public partial class TwoFactorPanel : UserControl
    {
        /// <summary>
        /// Initializes the panel without data.
        /// </summary>
        public TwoFactorPanel()
        {
            InitializeComponent();
            TwoFactorPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
        }

        /// <summary>
        /// Occurs when the player asks to turn the verification on or off.
        /// </summary>
        public event Action ChangeRequested;

        /// <summary>
        /// Occurs when the player asks for new backup codes.
        /// </summary>
        public event Action BackupCodesRequested;

        /// <summary>
        /// Gets a value indicating whether the verification is on.
        /// </summary>
        public bool IsTwoFactorEnabled { get; private set; }

        /// <summary>
        /// Gets the password that the player wrote to confirm the change.
        /// </summary>
        public string Password
        {
            get { return TwoFactorPasswordBox.Password; }
        }

        /// <summary>
        /// Shows whether the verification is on.
        /// </summary>
        /// <param name="isEnabled">True if the verification is on.</param>
        public void ShowState(bool isEnabled)
        {
            IsTwoFactorEnabled = isEnabled;
            TwoFactorToggleButton.Content = isEnabled
                ? Strings.Settings_Security_ButtonTwoFactorDisable
                : Strings.Settings_Security_ButtonTwoFactorEnable;
            TwoFactorPasswordBox.Visibility = isEnabled ? Visibility.Visible : Visibility.Collapsed;
            TwoFactorToggleButton.IsEnabled = true;
            CreateBackupCodesButton.IsEnabled = isEnabled;

            if (!isEnabled)
            {
                BackupCodesStatusTextBlock.Text = Strings.Settings_Security_BackupCodesOff;
                BackupCodesTextBox.Clear();
                BackupCodesTextBox.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// Shows how many backup codes the player has left.
        /// </summary>
        /// <param name="codeCount">Backup codes that were not used.</param>
        public void ShowBackupCodeCount(int codeCount)
        {
            BackupCodesStatusTextBlock.Text = string.Format(Strings.Settings_Security_BackupCodesLeft, codeCount);
        }

        /// <summary>
        /// Shows the new backup codes, one in each line.
        /// </summary>
        /// <param name="codes">New backup codes.</param>
        public void ShowBackupCodes(IReadOnlyCollection<string> codes)
        {
            BackupCodesTextBox.Text = string.Join(Environment.NewLine, codes);
            BackupCodesTextBox.Visibility = Visibility.Visible;
            ShowBackupCodeCount(codes.Count);
        }

        /// <summary>
        /// Clears the password that the player wrote.
        /// </summary>
        public void ClearPassword()
        {
            TwoFactorPasswordBox.Clear();
        }

        /// <summary>
        /// Stops the player from asking again while the verification is being turned on or off.
        /// </summary>
        /// <param name="isChanging">True while the verification is changing.</param>
        public void SetChanging(bool isChanging)
        {
            TwoFactorToggleButton.IsEnabled = !isChanging;
        }

        /// <summary>
        /// Stops the player from asking again while the backup codes are being created.
        /// </summary>
        /// <param name="isCreating">True while the codes are being created.</param>
        public void SetCreatingCodes(bool isCreating)
        {
            CreateBackupCodesButton.IsEnabled = IsTwoFactorEnabled && !isCreating;
        }

        private void TwoFactorToggleButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeRequested?.Invoke();
        }

        private void CreateBackupCodesButton_Click(object sender, RoutedEventArgs e)
        {
            BackupCodesRequested?.Invoke();
        }
    }
}
