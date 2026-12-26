using System;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Audio;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Settings;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Button of the game that opens the choices about the music, the sounds and the help with the points.
    /// </summary>
    public partial class GameSettingsPanel : UserControl
    {
        private AudioSettings _audio;
        private GameplaySettings _gameplay;

        /// <summary>
        /// Initializes the panel without settings.
        /// </summary>
        public GameSettingsPanel()
        {
            InitializeComponent();
            MusicVolumeSlider.Minimum = AudioSettings.MinVolume;
            MusicVolumeSlider.Maximum = AudioSettings.MaxVolume;
        }

        /// <summary>
        /// Occurs when the player shows or hides the points that each category would give.
        /// </summary>
        public event EventHandler PotentialPointsChanged;

        /// <summary>
        /// Shows the settings of the player and lets the panel change them.
        /// </summary>
        /// <param name="audio">Settings of the sounds and the music.</param>
        /// <param name="gameplay">Settings of the help during the game.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public void Show(AudioSettings audio, GameplaySettings gameplay)
        {
            _audio = audio ?? throw new ArgumentNullException(nameof(audio), LogMessages.NullAudioMessage);
            _gameplay = gameplay ?? throw new ArgumentNullException(nameof(gameplay), LogMessages.NullGameplayMessage);
            MusicVolumeSlider.Value = audio.MusicVolume;
            SoundEffectsCheckBox.IsChecked = audio.AreEffectsEnabled;
            PotentialPointsCheckBox.IsChecked = gameplay.ShowsPotentialPoints;
            RenderMuteMusicButton();
        }

        private void MuteMusicButton_Click(object sender, RoutedEventArgs e)
        {
            _audio.SetMusicMuted(!_audio.IsMusicMuted);
            RenderMuteMusicButton();
        }

        private void MusicVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            _audio?.SetMusicVolume((int)e.NewValue);
        }

        private void SoundEffectsCheckBox_Click(object sender, RoutedEventArgs e)
        {
            _audio.SetEffectsEnabled(SoundEffectsCheckBox.IsChecked == true);
        }

        private void RenderMuteMusicButton()
        {
            MuteMusicButton.Content = _audio.IsMusicMuted
                ? Strings.Game_Sidebar_ButtonUnmuteMusic
                : Strings.Game_Sidebar_ButtonMuteMusic;
        }

        private void PotentialPointsCheckBox_Click(object sender, RoutedEventArgs e)
        {
            _gameplay.SetShowPotentialPoints(PotentialPointsCheckBox.IsChecked == true);
            PotentialPointsChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
