using System.Windows;
using System.Windows.Controls;

namespace YachtDice.Utils
{
    /// <summary>
    /// Remembers whether each password box has something typed. WPF does not let a style know it, and the style
    /// needs it to hide the example when the player starts to type. The password itself is never kept.
    /// </summary>
    public static class PasswordPresence
    {
        private const string HasPasswordPropertyName = "HasPassword";

        /// <summary>
        /// Property that is true when the password box is not empty.
        /// </summary>
        public static readonly DependencyProperty HasPasswordProperty = DependencyProperty.RegisterAttached(
            HasPasswordPropertyName,
            typeof(bool),
            typeof(PasswordPresence),
            new PropertyMetadata(false));

        /// <summary>
        /// Starts watching every password box of the application.
        /// </summary>
        public static void Register()
        {
            EventManager.RegisterClassHandler(
                typeof(PasswordBox),
                PasswordBox.PasswordChangedEvent,
                new RoutedEventHandler(HandlePasswordChanged));
        }

        /// <summary>
        /// Gets whether the password box has something typed. WPF needs this method to use the property in a style.
        /// </summary>
        /// <param name="element">Password box to check.</param>
        /// <returns>True if the password box is not empty.</returns>
        public static bool GetHasPassword(DependencyObject element)
        {
            return (bool)element.GetValue(HasPasswordProperty);
        }

        private static void HandlePasswordChanged(object sender, RoutedEventArgs e)
        {
            var passwordBox = (PasswordBox)sender;
            bool hasPassword = passwordBox.Password.Length > 0;

            passwordBox.SetValue(HasPasswordProperty, hasPassword);
        }
    }
}
