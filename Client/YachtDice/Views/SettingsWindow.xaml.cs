using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Actions;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Settings;
using YachtDice.Composition;
using YachtDice.Drawings;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;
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
        private readonly AccountGateway _accountGateway;
        private readonly AppLogger _logger = new AppLogger(typeof(SettingsWindow));

        private bool _isInitializing;

        /// <summary>
        /// Initializes the settings window for the given player.
        /// </summary>
        /// <param name="session">Session of the player who opens the settings.</param>
        /// <param name="accountGateway">Connection to the account of the player.</param>
        public SettingsWindow(PlayerSession session, AccountGateway accountGateway)
        {
            InitializeComponent();
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _accountGateway = accountGateway ?? throw new ArgumentNullException(nameof(accountGateway),
                LogMessages.NullDependencyMessage);
            _isInitializing = true;

            AccountUsernamePanel.Show(session.DisplayName, !session.IsGuest);
            LanguageComboBox.SelectedIndex = LanguageCatalog.IndexOf(App.CurrentCultureCode);
            DarkThemeToggleSwitch.IsOn = App.IsDarkTheme;
            PotentialPointsToggleSwitch.IsOn = session.Services.Gameplay.ShowsPotentialPoints;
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
            WindowFactory windows = _session.Services.Windows;
            PasswordController password = windows.CreateController<PasswordController>(_session);
            TwoFactorController twoFactor = windows.CreateController<TwoFactorController>(_session);
            PasskeysController passkeys = windows.CreateController<PasskeysController>(_session);
            DeleteAccountController accountDeletion = windows.CreateController<DeleteAccountController>(_session);

            password.Attach(AccountPasswordPanel);
            twoFactor.Attach(AccountTwoFactorPanel);
            passkeys.Attach(AccountPasskeysPanel);
            accountDeletion.Attach(PrivacyPanel);

            _ = twoFactor.LoadAsync();
            _ = password.LoadAsync();
            _ = passkeys.LoadAsync();
        }

        private void ApplyGuestRestrictions()
        {
            SecurityNavButton.IsEnabled = false;
            PrivacyNavButton.IsEnabled = false;
            EditProfileButton.IsEnabled = false;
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

        private void DarkThemeToggleSwitch_Toggled(object sender, EventArgs e)
        {
            App.SetTheme(!App.IsDarkTheme);
            ReopenSettingsWindow(AppearanceSection);
        }

        private void PotentialPointsToggleSwitch_Toggled(object sender, EventArgs e)
        {
            GameplaySettings gameplay = _session.Services.Gameplay;

            gameplay.SetShowPotentialPoints(!gameplay.ShowsPotentialPoints);
            PotentialPointsToggleSwitch.IsOn = gameplay.ShowsPotentialPoints;
        }

        private async void AccountUsernamePanel_SaveRequested(object sender, EventArgs e)
        {
            AccountUsernamePanel.IsEnabled = false;
            await GatewayCallRunner.RunAsync(this, _logger, ChangeUsernameAsync);
            AccountUsernamePanel.IsEnabled = true;
        }

        private async Task ChangeUsernameAsync()
        {
            string newUsername = AccountUsernamePanel.NewUsername;
            UsernameChangeResultCode result =
                await _accountGateway.ChangeUsernameAsync(_session.SessionToken, newUsername);

            if (result == UsernameChangeResultCode.Success)
            {
                PlayerSession renamedSession = _session.Rename(newUsername);

                CustomDialogWindow.ShowMessage(this, Strings.Settings_Username_Changed);
                WindowNavigator.SwitchTo(
                    this,
                    renamedSession.Services.Windows.Create<SettingsWindow, PlayerSession>(renamedSession));
            }
            else
            {
                CustomDialogWindow.ShowMessage(this, UsernameChangeMessages.GetMessage(result));
            }
        }

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(
                this,
                _session.Services.Windows.Create<ProfileWindow, PlayerSession>(_session));
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.OpenMenu(this, _session);
        }
    }
}
