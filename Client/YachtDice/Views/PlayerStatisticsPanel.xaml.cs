using System.Windows.Controls;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Panel of the menu with the games, the wins and the best score of the player. It only shows the data; the
    /// window asks the server for it.
    /// </summary>
    public partial class PlayerStatisticsPanel : UserControl
    {
        /// <summary>
        /// Initializes the panel with every count in zero.
        /// </summary>
        public PlayerStatisticsPanel()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Shows the statistics of the player.
        /// </summary>
        /// <param name="statistics">Statistics that the server calculated.</param>
        public void Show(PlayerStatistics statistics)
        {
            StatGamesTextBlock.Text = statistics.GamesPlayed.ToString();
            StatWinsTextBlock.Text = statistics.Wins.ToString();
            StatBestScoreTextBlock.Text = statistics.BestScore.ToString();
            StatWinRateTextBlock.Text = string.Format(
                Strings.Global_FormatPercentage,
                statistics.WinRatePercentage);
            StatComputerTextBlock.Text = string.Format(
                Strings.MainMenu_Play_StatComputer,
                statistics.GamesAgainstComputer,
                statistics.WinsAgainstComputer);
        }
    }
}
