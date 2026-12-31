using System.Configuration;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Settings;
using YachtDice.Properties;

namespace YachtDice.Utils
{
    /// <summary>
    /// Reads and saves the preferences of the player in the user settings of Windows, so the language, the
    /// theme, the audio and the help while playing stay the same the next time the game opens. If the settings
    /// file is damaged, the error is only written to the log and the game uses the default preferences: the
    /// player does not need to know, because the game works the same and the next save writes a good file.
    /// </summary>
    public sealed class PreferencesStore
    {
        private readonly AppLogger _logger = new AppLogger(typeof(PreferencesStore));

        /// <summary>
        /// Reads the preferences saved in the last session. The game reads them when it starts, before any window
        /// is open and without waiting for another task, so the language is set in the thread of the windows and
        /// stays set.
        /// </summary>
        /// <returns>The saved preferences, checked, or the default ones when they cannot be read.</returns>
        public UserPreferences Load()
        {
            var preferences = new UserPreferences();

            try
            {
                Settings savedSettings = Settings.Default;

                preferences = new UserPreferences
                {
                    CultureCode = savedSettings.CultureCode,
                    IsDarkTheme = savedSettings.IsDarkTheme,
                    AreEffectsEnabled = savedSettings.AreEffectsEnabled,
                    IsMusicMuted = savedSettings.IsMusicMuted,
                    MusicVolume = savedSettings.MusicVolume,
                    ShowsPotentialPoints = savedSettings.ShowsPotentialPoints
                };
            }
            catch (ConfigurationErrorsException ex)
            {
                _logger.Error(ex, LogMessages.LoadFailedLogMessage);
            }

            return preferences.Normalize();
        }

        /// <summary>
        /// Saves the preferences so the next session starts with them, without blocking the window that is open.
        /// </summary>
        /// <param name="preferences">Current preferences of the player.</param>
        /// <returns>A task that ends when the preferences are written.</returns>
        public async Task SaveAsync(UserPreferences preferences)
        {
            await Task.Run(() => Save(preferences));
        }

        private void Save(UserPreferences preferences)
        {
            try
            {
                Settings savedSettings = Settings.Default;

                savedSettings.CultureCode = preferences.CultureCode;
                savedSettings.IsDarkTheme = preferences.IsDarkTheme;
                savedSettings.AreEffectsEnabled = preferences.AreEffectsEnabled;
                savedSettings.IsMusicMuted = preferences.IsMusicMuted;
                savedSettings.MusicVolume = preferences.MusicVolume;
                savedSettings.ShowsPotentialPoints = preferences.ShowsPotentialPoints;
                savedSettings.Save();
            }
            catch (ConfigurationErrorsException ex)
            {
                _logger.Error(ex, LogMessages.SaveFailedLogMessage);
            }
        }
    }
}
