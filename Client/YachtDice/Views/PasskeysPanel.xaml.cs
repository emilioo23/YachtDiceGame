using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Models;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings that lists the passkeys of the player and lets the player add or remove one.
    /// </summary>
    public partial class PasskeysPanel : UserControl
    {
        private const int NoSelection = -1;
        private const int FirstItem = 0;
        private const int SinglePasskey = 1;

        /// <summary>
        /// Initializes the panel without data.
        /// </summary>
        public PasskeysPanel()
        {
            InitializeComponent();
            PasskeyPasswordBox.MaxLength = RegistrationLimits.PasswordMaxLength;
        }

        /// <summary>
        /// Occurs when the player asks to add a passkey.
        /// </summary>
        public event Action AddRequested;

        /// <summary>
        /// Occurs when the player asks to remove the selected passkey.
        /// </summary>
        public event Action RemoveRequested;

        /// <summary>
        /// Gets a value indicating whether a passkey is selected.
        /// </summary>
        public bool HasSelection
        {
            get { return PasskeysComboBox.SelectedValue != null; }
        }

        /// <summary>
        /// Gets the identifier of the selected passkey. Only valid when a passkey is selected.
        /// </summary>
        public int SelectedPasskeyId
        {
            get { return (int)PasskeysComboBox.SelectedValue; }
        }

        /// <summary>
        /// Gets the password that the player wrote to remove the passkey.
        /// </summary>
        public string Password
        {
            get { return PasskeyPasswordBox.Password; }
        }

        /// <summary>
        /// Shows the passkeys of the player.
        /// </summary>
        /// <param name="passkeys">Passkeys of the player.</param>
        /// <param name="isAvailable">True if this computer can create passkeys.</param>
        public void ShowPasskeys(IReadOnlyCollection<PasskeyRow> passkeys, bool isAvailable)
        {
            bool hasPasskeys = passkeys.Count > 0;
            string statusText = Strings.Passkey_ErrorUnavailable;

            if (isAvailable)
            {
                statusText = BuildPasskeysCountText(passkeys.Count);
            }

            PasskeysStatusTextBlock.Text = statusText;
            AddPasskeyButton.IsEnabled = isAvailable;
            PasskeysComboBox.ItemsSource = passkeys;
            PasskeysComboBox.SelectedIndex = hasPasskeys ? FirstItem : NoSelection;
            RemovePasskeyButton.IsEnabled = hasPasskeys;
        }

        /// <summary>
        /// Clears the password that the player wrote.
        /// </summary>
        public void ClearPassword()
        {
            PasskeyPasswordBox.Clear();
        }

        /// <summary>
        /// Stops the player from asking again while a passkey is being added.
        /// </summary>
        /// <param name="isAdding">True while the passkey is being added.</param>
        public void SetAdding(bool isAdding)
        {
            AddPasskeyButton.IsEnabled = !isAdding;
        }

        /// <summary>
        /// Stops the player from asking again while a passkey is being removed.
        /// </summary>
        /// <param name="isRemoving">True while the passkey is being removed.</param>
        public void SetRemoving(bool isRemoving)
        {
            RemovePasskeyButton.IsEnabled = !isRemoving && PasskeysComboBox.HasItems;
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

        private void RemovePasskeyButton_Click(object sender, RoutedEventArgs e)
        {
            RemoveRequested?.Invoke();
        }

        private void AddPasskeyButton_Click(object sender, RoutedEventArgs e)
        {
            AddRequested?.Invoke();
        }
    }
}
