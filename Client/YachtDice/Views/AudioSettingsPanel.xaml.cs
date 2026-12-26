using System;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Audio;
using YachtDice.Client.Logic.Logging;

namespace YachtDice.Views
{
    /// <summary>
    /// Part of the settings that turns the sounds and the music on or off and sets the volume.
    /// </summary>
    public partial class AudioSettingsPanel : UserControl
    {
        private AudioSettings _audio;

        /// <summary>
        /// Initializes the panel without settings.
        /// </summary>
        public AudioSettingsPanel()
        {
            InitializeComponent();
            MusicVolumeSlider.Minimum = AudioSettings.MinVolume;
            MusicVolumeSlider.Maximum = AudioSettings.MaxVolume;
        }

        /// <summary>
        /// Shows the settings of the player and lets the panel change them.
        /// </summary>
        /// <param name="audio">Settings of the sounds and the music.</param>
        /// <exception cref="ArgumentNullException">The settings are null.</exception>
        public void Show(AudioSettings audio)
        {
            if (audio == null)
            {
                throw new ArgumentNullException(nameof(audio), LogMessages.NullDependencyMessage);
            }

            SoundsToggle.IsOn = audio.AreEffectsEnabled;
            MusicToggle.IsOn = !audio.IsMusicMuted;
            MusicVolumeSlider.Value = audio.MusicVolume;
            _audio = audio;
        }

        private void SoundsToggle_Toggled(object sender, EventArgs e)
        {
            _audio.SetEffectsEnabled(!_audio.AreEffectsEnabled);
            SoundsToggle.IsOn = _audio.AreEffectsEnabled;
        }

        private void MusicToggle_Toggled(object sender, EventArgs e)
        {
            _audio.SetMusicMuted(!_audio.IsMusicMuted);
            MusicToggle.IsOn = !_audio.IsMusicMuted;
        }

        private void MusicVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            _audio?.SetMusicVolume((int)e.NewValue);
        }
    }
}
