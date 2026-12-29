using System;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Authentication;
using YachtDice.Client.Logic.Logging;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings that shows the username and lets the player type a new one.
    /// </summary>
    public partial class UsernamePanel : UserControl
    {
        /// <summary>
        /// Initializes the panel without a username.
        /// </summary>
        public UsernamePanel()
        {
            InitializeComponent();
            NewUsernameTextBox.MaxLength = RegistrationLimits.UsernameMaxLength;
            NewUsernameTextBox.TextChanged += NewUsernameTextBox_TextChanged;
        }

        /// <summary>
        /// Occurs when the player asks to save the username that is written.
        /// </summary>
        public event EventHandler SaveRequested;

        /// <summary>
        /// Gets the username that the player typed, without spaces at the ends.
        /// </summary>
        public string NewUsername
        {
            get { return NewUsernameTextBox.Text.Trim(); }
        }

        /// <summary>
        /// Shows the username of the player.
        /// </summary>
        /// <param name="username">Username that the player has now.</param>
        /// <param name="canChange">Whether the player can change it. A guest cannot.</param>
        /// <exception cref="ArgumentNullException">The username is null.</exception>
        public void Show(string username, bool canChange)
        {
            if (username == null)
            {
                throw new ArgumentNullException(nameof(username), LogMessages.NullPlayerNameMessage);
            }

            CurrentUsernameTextBlock.Text = username;
            ChangeUsernameToggleButton.IsEnabled = canChange;
        }

        private void ChangeUsernameToggleButton_Click(object sender, RoutedEventArgs e)
        {
            bool shouldShow = ChangeUsernamePanel.Visibility != Visibility.Visible;

            NewUsernameTextBox.Text = CurrentUsernameTextBlock.Text;
            SaveUsernameButton.IsEnabled = false;
            ChangeUsernamePanel.Visibility = shouldShow ? Visibility.Visible : Visibility.Collapsed;

            if (shouldShow)
            {
                NewUsernameTextBox.Focus();
                NewUsernameTextBox.SelectAll();
            }
        }

        private void NewUsernameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            SaveUsernameButton.IsEnabled = NewUsername.Length > 0 && NewUsername != CurrentUsernameTextBlock.Text;
        }

        private void SaveUsernameButton_Click(object sender, RoutedEventArgs e)
        {
            SaveRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
