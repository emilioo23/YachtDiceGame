using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using YachtDice.Client.Logic.Logging;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.PlayerServiceReference;

namespace YachtDice.Views
{
    /// <summary>
    /// Dialog that shows the scorecards of every registered player of a past game.
    /// </summary>
    public partial class GameScorecardsWindow : Window
    {
        /// <summary>
        /// Initializes the dialog with the scorecards that the server sent.
        /// </summary>
        /// <param name="scorecards">Scorecards of the game; it can be empty for old games.</param>
        public GameScorecardsWindow(IReadOnlyList<SavedScorecard> scorecards)
        {
            if (scorecards == null)
            {
                throw new ArgumentNullException(nameof(scorecards), LogMessages.NullScorecardsMessage);
            }

            InitializeComponent();

            Func<SavedScorecard, ScorecardView> createView = CreateView;

            ScorecardsItemsControl.ItemsSource = scorecards.Select(createView).ToList();
            EmptyTextBlock.Visibility = scorecards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private static ScorecardView CreateView(SavedScorecard scorecard)
        {
            var scorecardView = new ScorecardView
            {
                Title = SavedScorecardTexts.CreateTitle(scorecard),
                Lines = SavedScorecardTexts.CreateLines(scorecard)
            };

            return scorecardView;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }
    }
}
