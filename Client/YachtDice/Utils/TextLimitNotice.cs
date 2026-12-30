using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using YachtDice.Resources;

namespace YachtDice.Utils
{
    /// <summary>
    /// Tells the player the most characters that a box accepts when the player tries to type or paste past it.
    /// Without the notice the box ignores the extra characters and the player does not know why.
    /// </summary>
    public static class TextLimitNotice
    {
        private const int NoLimit = 0;
        private const int NoticeSeconds = 3;

        private static readonly ToolTip _noticeToolTip = new ToolTip { Placement = PlacementMode.Bottom };
        private static readonly DispatcherTimer _hideTimer = CreateHideTimer();

        /// <summary>
        /// Starts watching every text box and password box of the application.
        /// </summary>
        public static void Register()
        {
            EventManager.RegisterClassHandler(
                typeof(TextBox),
                UIElement.PreviewTextInputEvent,
                new TextCompositionEventHandler(HandleTextBoxInput));
            EventManager.RegisterClassHandler(
                typeof(PasswordBox),
                UIElement.PreviewTextInputEvent,
                new TextCompositionEventHandler(HandlePasswordBoxInput));
            EventManager.RegisterClassHandler(
                typeof(TextBox),
                DataObject.PastingEvent,
                new DataObjectPastingEventHandler(HandleTextBoxPasting));
            EventManager.RegisterClassHandler(
                typeof(PasswordBox),
                DataObject.PastingEvent,
                new DataObjectPastingEventHandler(HandlePasswordBoxPasting));
        }

        private static DispatcherTimer CreateHideTimer()
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(NoticeSeconds) };

            timer.Tick += HandleHideTimerTick;

            return timer;
        }

        private static void HandleHideTimerTick(object sender, EventArgs e)
        {
            _hideTimer.Stop();
            _noticeToolTip.IsOpen = false;
        }

        private static void HandleTextBoxInput(object sender, TextCompositionEventArgs e)
        {
            WarnIfTextBoxOverflows((TextBox)sender, e.Text);
        }

        private static void HandleTextBoxPasting(object sender, DataObjectPastingEventArgs e)
        {
            WarnIfTextBoxOverflows((TextBox)sender, ReadPastedText(e.DataObject));
        }

        private static void HandlePasswordBoxInput(object sender, TextCompositionEventArgs e)
        {
            WarnIfPasswordBoxOverflows((PasswordBox)sender, e.Text);
        }

        private static void HandlePasswordBoxPasting(object sender, DataObjectPastingEventArgs e)
        {
            WarnIfPasswordBoxOverflows((PasswordBox)sender, ReadPastedText(e.DataObject));
        }

        private static string ReadPastedText(IDataObject pastedData)
        {
            string pastedText = string.Empty;

            if (pastedData.GetDataPresent(DataFormats.UnicodeText))
            {
                pastedText = (string)pastedData.GetData(DataFormats.UnicodeText);
            }

            return pastedText.TrimEnd();
        }

        private static void WarnIfTextBoxOverflows(TextBox textBox, string addedText)
        {
            int keptLength = textBox.Text.Length - textBox.SelectionLength;

            ShowNoticeIfTooLong(textBox, keptLength + addedText.Length, textBox.MaxLength);
        }

        private static void WarnIfPasswordBoxOverflows(PasswordBox passwordBox, string addedText)
        {
            ShowNoticeIfTooLong(passwordBox, passwordBox.Password.Length + addedText.Length, passwordBox.MaxLength);
        }

        private static void ShowNoticeIfTooLong(UIElement limitedElement, int wantedLength, int maxLength)
        {
            bool hasLimit = maxLength > NoLimit;

            if (hasLimit && wantedLength > maxLength)
            {
                ShowNotice(limitedElement, maxLength);
            }
        }

        private static void ShowNotice(UIElement limitedElement, int maxLength)
        {
            _noticeToolTip.Content = string.Format(Strings.Global_TextLimitFormat, maxLength);
            _noticeToolTip.PlacementTarget = limitedElement;
            _noticeToolTip.IsOpen = true;
            _hideTimer.Stop();
            _hideTimer.Start();
        }
    }
}
