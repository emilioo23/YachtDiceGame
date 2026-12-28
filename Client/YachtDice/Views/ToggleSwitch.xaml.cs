using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using YachtDice.Drawings;

namespace YachtDice.Views
{
    /// <summary>
    /// Switch of the settings with two positions, on and off. The window decides what each click changes.
    /// </summary>
    public partial class ToggleSwitch : UserControl
    {
        private const int KnobMargin = 3;
        private const int NoMargin = 0;

        private bool _isOn;

        /// <summary>
        /// Initializes the switch turned off.
        /// </summary>
        public ToggleSwitch()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Occurs when the player clicks the switch.
        /// </summary>
        public event EventHandler Toggled;

        /// <summary>
        /// Gets or sets a value indicating whether the switch is turned on.
        /// </summary>
        public bool IsOn
        {
            get
            {
                return _isOn;
            }

            set
            {
                _isOn = value;
                ShowPosition();
            }
        }

        private void ShowPosition()
        {
            string trackBrushKey = ThemeResourceKeys.BorderBrushKey;
            HorizontalAlignment knobAlignment = HorizontalAlignment.Left;
            var knobMargin = new Thickness(KnobMargin, NoMargin, NoMargin, NoMargin);

            if (_isOn)
            {
                trackBrushKey = ThemeResourceKeys.FeltLightBrushKey;
                knobAlignment = HorizontalAlignment.Right;
                knobMargin = new Thickness(NoMargin, NoMargin, KnobMargin, NoMargin);
            }

            TrackBorder.Background = (SolidColorBrush)FindResource(trackBrushKey);
            KnobBorder.HorizontalAlignment = knobAlignment;
            KnobBorder.Margin = knobMargin;
        }

        private void TrackBorder_Click(object sender, MouseButtonEventArgs e)
        {
            Toggled?.Invoke(this, EventArgs.Empty);
        }
    }
}
