using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Players;
using YachtDice.Drawings;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Card of the menu that shows who the player is: avatar, flag, name, title and progress of the level. It
    /// only shows the data; the window asks the server for it.
    /// </summary>
    public partial class PlayerCard : UserControl
    {
        private const int DefaultPlayerLevel = 1;
        private const double LevelBarAnimationSeconds = 0.8;

        /// <summary>
        /// Initializes the card without a player.
        /// </summary>
        public PlayerCard()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Occurs when the player wants to edit the profile.
        /// </summary>
        public event Action EditRequested;

        /// <summary>
        /// Shows the name of the player and the first level until the data of the server arrives.
        /// </summary>
        /// <param name="session">Session of the player.</param>
        /// <exception cref="ArgumentNullException">The session is null.</exception>
        public void ShowPlayer(PlayerSession session)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            }

            PlayerNameTextBlock.Text = session.DisplayName;
            PlayerInitialTextBlock.Text = InitialLetter.From(session.DisplayName, Strings.Global_UnknownInitial);
            EditProfileButton.IsEnabled = !session.IsGuest;
            ShowLevel(DefaultPlayerLevel);
        }

        /// <summary>
        /// Shows the level of the player.
        /// </summary>
        /// <param name="level">Level of the player.</param>
        public void ShowLevel(int level)
        {
            PlayerLevelTextBlock.Text = string.Format(Strings.MainMenu_PlayerLevel, level);
        }

        /// <summary>
        /// Shows the avatar, the flag, the title and the progress of the level of a registered player.
        /// </summary>
        /// <param name="profile">Profile of the player.</param>
        public void ShowProfile(PlayerProfile profile)
        {
            AnimateLevelBar(LevelProgress.GetFraction(
                profile.Experience,
                profile.LevelStartExperience,
                profile.NextLevelExperience));
            PlayerTitleTextBlock.Text = ProgressTexts.GetTitleName(profile.TitleId);
            ShowFlag(profile.FlagCode);
            PlayerAvatarImage.Source = AvatarImages.Get(profile.AvatarId);
            PlayerAvatarImage.Visibility = Visibility.Visible;
            PlayerInitialTextBlock.Visibility = Visibility.Collapsed;
        }

        private void AnimateLevelBar(double fraction)
        {
            var growth = new DoubleAnimation(
                LevelProgress.EmptyFraction,
                fraction,
                TimeSpan.FromSeconds(LevelBarAnimationSeconds))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            LevelBarScale.BeginAnimation(ScaleTransform.ScaleXProperty, growth);
        }

        private void ShowFlag(string flagCode)
        {
            bool hasFlag = FlagCodes.IsKnown(flagCode);

            PlayerFlagImage.Source = null;
            PlayerFlagImage.Visibility = Visibility.Collapsed;

            if (hasFlag)
            {
                PlayerFlagImage.Source = FlagImages.Get(flagCode);
                PlayerFlagImage.Visibility = Visibility.Visible;
            }
        }

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            EditRequested?.Invoke();
        }
    }
}
