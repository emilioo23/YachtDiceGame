using System.Windows;
using YachtDice.Composition;
using YachtDice.Models;
using YachtDice.Views;

namespace YachtDice.Navigation
{
    /// <summary>
    /// Changes the window that the player sees.
    /// </summary>
    public static class WindowNavigator
    {
        /// <summary>
        /// Opens a window and closes the one that was open.
        /// </summary>
        /// <param name="currentWindow">Window that is open now.</param>
        /// <param name="nextWindow">Window to open.</param>
        public static void SwitchTo(Window currentWindow, Window nextWindow)
        {
            KeepPlace(currentWindow, nextWindow);
            nextWindow.Show();
            currentWindow.Close();
        }

        /// <summary>
        /// Opens the main menu and closes the window that was open.
        /// </summary>
        /// <param name="currentWindow">Window that is open now.</param>
        /// <param name="session">Session of the player who enters the menu.</param>
        public static void OpenMenu(Window currentWindow, PlayerSession session)
        {
            SwitchTo(currentWindow, session.Services.Windows.CreateMenu(session));
        }

        /// <summary>
        /// Opens the login window and closes the window that was open.
        /// </summary>
        /// <param name="currentWindow">Window that is open now.</param>
        /// <param name="services">Components that the windows share while the application is open.</param>
        public static void OpenLogin(Window currentWindow, ClientServices services)
        {
            SwitchTo(currentWindow, services.Windows.Create<LoginWindow>());
        }

        private static void KeepPlace(Window currentWindow, Window nextWindow)
        {
            bool isNormal = currentWindow.WindowState == WindowState.Normal;
            bool canKeepPlace = currentWindow.IsLoaded && isNormal && nextWindow.ResizeMode != ResizeMode.NoResize;

            if (canKeepPlace)
            {
                nextWindow.WindowStartupLocation = WindowStartupLocation.Manual;
                nextWindow.Left = currentWindow.Left;
                nextWindow.Top = currentWindow.Top;
                nextWindow.Width = currentWindow.ActualWidth;
                nextWindow.Height = currentWindow.ActualHeight;
            }
            else if (currentWindow.IsLoaded && currentWindow.WindowState == WindowState.Maximized
                && nextWindow.ResizeMode != ResizeMode.NoResize)
            {
                nextWindow.WindowState = WindowState.Maximized;
            }
        }
    }
}
