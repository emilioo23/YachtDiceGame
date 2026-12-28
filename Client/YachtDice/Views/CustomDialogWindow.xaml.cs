using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using YachtDice.Client.Logic.Logging;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Dialog window that shows a message to the player with one or two buttons.
    /// </summary>
    public partial class CustomDialogWindow : Window
    {
        /// <summary>
        /// Initializes the dialog with the given texts.
        /// </summary>
        /// <param name="dialogContent">Texts that the dialog shows.</param>
        public CustomDialogWindow(DialogContent dialogContent)
        {
            DialogContent content = dialogContent
                ?? throw new ArgumentNullException(nameof(dialogContent), LogMessages.NullDialogContentMessage);

            InitializeComponent();

            TitleText.Text = string.IsNullOrEmpty(content.Title) ? Strings.Auth_Logo : content.Title;
            MessageText.Text = content.Message;
            ShowButtonTexts(content);
        }

        /// <summary>
        /// Shows a message over a window and waits until the player closes it. If the same message is already
        /// open over the window, for example because two calls failed at the same time, it is not shown again.
        /// </summary>
        /// <param name="owner">Window over which the dialog is shown; if it is already closed, the dialog is
        /// shown in the center of the screen.</param>
        /// <param name="message">Text of the message.</param>
        public static void ShowMessage(Window owner, string message)
        {
            Window usableOwner = FindUsableOwner(owner);

            if (!IsMessageOpen(usableOwner, message))
            {
                CreateDialog(new DialogContent { Message = message }, usableOwner).ShowDialog();
            }
        }

        /// <summary>
        /// Asks the player to confirm an action and waits for the answer. The dialog has an accept button and
        /// a cancel button.
        /// </summary>
        /// <param name="owner">Window over which the dialog is shown; if it is already closed, the dialog is
        /// shown in the center of the screen.</param>
        /// <param name="message">Question that the player must answer.</param>
        /// <returns>True if the player accepted; false if the player cancelled.</returns>
        public static bool Confirm(Window owner, string message)
        {
            var content = new DialogContent
            {
                Message = message,
                PrimaryButtonText = Strings.Dialogs_ButtonOK,
                SecondaryButtonText = Strings.Dialogs_ButtonCancel
            };

            return CreateDialog(content, FindUsableOwner(owner)).ShowDialog() == true;
        }

        private static bool IsMessageOpen(Window owner, string message)
        {
            bool hasOwner = owner != null;
            Func<CustomDialogWindow, bool> showsMessage = dialog => dialog.MessageText.Text == message;

            return hasOwner && owner.OwnedWindows.OfType<CustomDialogWindow>().Any(showsMessage);
        }

        private static Window FindUsableOwner(Window owner)
        {
            bool isShown = owner != null && PresentationSource.FromVisual(owner) != null;

            return isShown ? owner : null;
        }

        private static CustomDialogWindow CreateDialog(DialogContent content, Window owner)
        {
            var dialog = new CustomDialogWindow(content);

            if (owner == null)
            {
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            else
            {
                dialog.Owner = owner;
            }

            return dialog;
        }

        private void ShowButtonTexts(DialogContent dialogContent)
        {
            if (!string.IsNullOrEmpty(dialogContent.PrimaryButtonText))
            {
                PrimaryButton.Content = dialogContent.PrimaryButtonText;
            }

            if (!string.IsNullOrEmpty(dialogContent.SecondaryButtonText))
            {
                SecondaryButton.Content = dialogContent.SecondaryButtonText;
                SecondaryButton.Visibility = Visibility.Visible;
            }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void PrimaryButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void SecondaryButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
