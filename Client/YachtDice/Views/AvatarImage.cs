using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Avatars;
using YachtDice.Drawings;

namespace YachtDice.Views
{
    /// <summary>
    /// Shows the picture of an avatar from its identifier, so a window only has to bind the number.
    /// </summary>
    public class AvatarImage : Image
    {
        /// <summary>
        /// Property that holds the identifier of the avatar.
        /// </summary>
        public static readonly DependencyProperty AvatarIdProperty = DependencyProperty.Register(
            nameof(AvatarId),
            typeof(int),
            typeof(AvatarImage),
            new PropertyMetadata(AvatarResourceKey.DefaultAvatarId, OnAvatarIdChanged));

        /// <summary>
        /// Initializes the picture with the default avatar.
        /// </summary>
        public AvatarImage()
        {
            Source = AvatarImages.Get(AvatarResourceKey.DefaultAvatarId);
        }

        /// <summary>
        /// Gets or sets the identifier of the avatar that is shown.
        /// </summary>
        public int AvatarId
        {
            get
            {
                return (int)GetValue(AvatarIdProperty);
            }

            set
            {
                SetValue(AvatarIdProperty, value);
            }
        }

        private static void OnAvatarIdChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            ((AvatarImage)sender).Source = AvatarImages.Get((int)e.NewValue);
        }
    }
}
