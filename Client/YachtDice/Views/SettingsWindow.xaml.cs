using System;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Settings;
using YachtDice.Gateway;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Settings window to adjust application preferences such as the theme and notifications.
    /// </summary>
    public partial class SettingsWindow : Window
    {
        /// <summary>
        /// Name of the section that has the password and the two-step verification.
        /// </summary>
        public const string SecuritySection = "Security";

        private const string AccountSection = "Account";
        private const string AppearanceSection = "Appearance";
        private const string NotificationsSection = "Notifications";
        private const string PreferencesSection = "Preferences";
        private const string PrivacySection = "Privacy";

        private readonly PlayerSession _session;
        private bool _isInitializing;

        /// <summary>
        /// Initializes the settings window for the given player.
        /// </summary>
        /// <param name="session">Session of the player who opens the settings.</param>
        public SettingsWindow(PlayerSession session)
        {
            InitializeComponent();
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _isInitializing = true;

            AccountUsernameTextBlock.Text = session.DisplayName;
            LanguageComboBox.SelectedIndex = LanguageCatalog.IndexOf(App.CurrentCultureCode);
            DarkThemeToggle.IsOn = App.IsDarkTheme;
            PotentialPointsToggle.IsOn = session.Services.Gameplay.ShowsPotentialPoints;
            NotificationsPanel.Show(session.Services.Audio);

            ShowSection(AccountSection);
            _isInitializing = false;

            if (session.IsGuest)
            {
                ApplyGuestRestrictions();
            }
            else
            {
                ShowAccountPanels();
            }
        }

        /// <summary>
        /// Saves the preferences of the player when the settings window closes.
        /// </summary>
        /// <param name="e">Event arguments.</param>
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            _ = App.SavePreferencesAsync();
        }

        private void ShowAccountPanels()
        {
            PasswordPanel passwordPanel = _session.Services.Windows.CreatePanel<PasswordPanel>(_session);
            TwoFactorPanel twoFactorPanel = _session.Services.Windows.CreatePanel<TwoFactorPanel>(_session);
            PasskeysPanel passkeysPanel = _session.Services.Windows.CreatePanel<PasskeysPanel>(_session);

            PasswordHost.Content = passwordPanel;
            TwoFactorHost.Content = twoFactorPanel;
            PasskeysHost.Content = passkeysPanel;
            PrivacyPanel.Content = _session.Services.Windows.CreatePanel<DeleteAccountPanel>(_session);

            _ = twoFactorPanel.LoadAsync();
            _ = passwordPanel.LoadAsync();
            _ = passkeysPanel.LoadAsync();
        }

        private void ApplyGuestRestrictions()
        {
            SecurityNavButton.IsEnabled = false;
            PrivacyNavButton.IsEnabled = false;
            ChangeUsernameButton.IsEnabled = false;
            EditProfileButton.IsEnabled = false;
        }

        /// <summary>
        /// Shows one section of the settings. The window starts with the account.
        /// </summary>
        /// <param name="sectionName">Name of the section.</param>
        public void ShowSection(string sectionName)
        {
            ShowSectionPanel(AccountPanel, AccountNavButton, sectionName == AccountSection);
            ShowSectionPanel(AppearancePanel, AppearanceNavButton, sectionName == AppearanceSection);
            ShowSectionPanel(SecurityPanel, SecurityNavButton, sectionName == SecuritySection);
            ShowSectionPanel(NotificationsPanel, NotificationsNavButton, sectionName == NotificationsSection);
            ShowSectionPanel(PreferencesPanel, PreferencesNavButton, sectionName == PreferencesSection);
            ShowSectionPanel(PrivacyPanel, PrivacyNavButton, sectionName == PrivacySection);
        }

        private void ShowSectionPanel(UIElement panel, Control navButton, bool isSelected)
        {
            panel.Visibility = isSelected ? Visibility.Visible : Visibility.Collapsed;

            string styleKey = ThemeResourceKeys.OutlineButtonStyleKey;

            if (isSelected)
            {
                styleKey = ThemeResourceKeys.ActiveTabStyleKey;
            }

            navButton.Style = (Style)FindResource(styleKey);
        }

        private void ReopenSettingsWindow(string sectionToShow)
        {
            SettingsWindow settingsWindow = _session.Services.Windows.Create<SettingsWindow, PlayerSession>(_session);

            settingsWindow.ShowSection(sectionToShow);
            WindowNavigator.SwitchTo(this, settingsWindow);
        }

        private void AccountNavButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(AccountSection);
        }

        private void AppearanceNavButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(AppearanceSection);
        }

        private void SecurityNavButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(SecuritySection);
        }

        private void NotificationsNavButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(NotificationsSection);
        }

        private void PreferencesNavButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(PreferencesSection);
        }

        private void PrivacyNavButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(PrivacySection);
        }

        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedItem = LanguageComboBox.SelectedItem as ComboBoxItem;

            if (!_isInitializing && selectedItem != null)
            {
                string cultureCode = selectedItem.Tag.ToString();
                App.SetCulture(cultureCode);
                ReopenSettingsWindow(PreferencesSection);
            }
        }

        private void DarkThemeToggle_Toggled(object sender, EventArgs e)
        {
            App.SetTheme(!App.IsDarkTheme);
            ReopenSettingsWindow(AppearanceSection);
        }

        private void PotentialPointsToggle_Toggled(object sender, EventArgs e)
        {
            GameplaySettings gameplay = _session.Services.Gameplay;

            gameplay.SetShowPotentialPoints(!gameplay.ShowsPotentialPoints);
            PotentialPointsToggle.IsOn = gameplay.ShowsPotentialPoints;
        }

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(
                this,
                _session.Services.Windows.Create<ProfileWindow, PlayerSession>(_session));
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _session.Services.Windows.CreateMenu(_session));
        }
    }
}