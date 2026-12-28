using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using YachtDice.Actions;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Players;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;
using YachtDice.Utils;
using KickHistoryEntry = YachtDice.RoomServiceReference.KickHistoryEntry;

namespace YachtDice.Views
{
    /// <summary>
    /// Window that shows the latest games that the player played, with who won each one.
    /// </summary>
    public partial class HistoryWindow : Window
    {
        private readonly PlayerSession _session;
        private readonly StatisticsGateway _gateway;
        private readonly RoomModerationGateway _moderationGateway;
        private readonly AppLogger _logger = new AppLogger(typeof(HistoryWindow));

        /// <summary>
        /// Opens the history of the player and starts loading the games.
        /// </summary>
        /// <param name="session">Session of the player who opens the history.</param>
        /// <param name="gateway">Connection to the service of the players.</param>
        /// <param name="moderationGateway">Connection to the history of the expulsions.</param>
        public HistoryWindow(PlayerSession session, StatisticsGateway gateway, RoomModerationGateway moderationGateway)
        {
            InitializeComponent();
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway),
                LogMessages.NullDependencyMessage);
            _moderationGateway = moderationGateway ?? throw new ArgumentNullException(nameof(moderationGateway),
                LogMessages.NullDependencyMessage);
            LanguageSwitcherControl.ReopenWindowFunc =
                () => session.Services.Windows.Create<HistoryWindow, PlayerSession>(session);

            if (_session.IsGuest)
            {
                EmptyTextBlock.Text = Strings.History_EmptyGuest;
            }

            _ = GatewayCallRunner.RunAsync(this, _logger, LoadHistoryAsync);
        }

        private async Task LoadHistoryAsync()
        {
            List<GameHistoryEntry> games =
                await _gateway.GetGameHistoryAsync(_session.SessionToken, _session.DisplayName);
            Func<GameHistoryEntry, HistoryRow> createRow = CreateRow;

            HistoryItemsControl.ItemsSource = games.Select(createRow).ToList();
            EmptyTextBlock.Visibility = games.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (!_session.IsGuest)
            {
                await LoadKicksAsync();
            }
        }

        private async Task LoadKicksAsync()
        {
            List<KickHistoryEntry> kicks = await _moderationGateway.GetKickHistoryAsync(_session.SessionToken);
            Func<KickHistoryEntry, KickRow> createRow = CreateKickRow;

            KicksItemsControl.ItemsSource = kicks.Select(createRow).ToList();
            KicksTitleTextBlock.Visibility = kicks.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        private KickRow CreateKickRow(KickHistoryEntry kick)
        {
            var kickRow = new KickRow
            {
                Text = KickHistoryTexts.Describe(kick, _session.DisplayName),
                DateText = kick.Date.ToLocalTime().ToString(DisplayFormats.ShortDateTime)
            };

            return kickRow;
        }

        private static HistoryRow CreateRow(GameHistoryEntry game)
        {
            var historyRow = new HistoryRow
            {
                IsWin = game.IsWin,
                IsAnnulled = game.IsAnnulled,
                GameId = game.GameId,
                ResultText = ReadResultText(game),
                OpponentsText = string.Format(Strings.History_VersusFormat, ReadOpponents(game)),
                ScoreText = ReadScore(game),
                DateText = game.PlayedAt.ToLocalTime().ToString(DisplayFormats.ShortDateTime)
            };

            return historyRow;
        }

        private static string ReadResultText(GameHistoryEntry game)
        {
            string resultText = game.IsWin ? Strings.History_Victory : Strings.History_Defeat;

            if (game.IsAnnulled)
            {
                resultText = Strings.History_Annulled;
            }

            return resultText;
        }

        private static string ReadOpponents(GameHistoryEntry game)
        {
            string opponents;

            if (game.IsAgainstComputer)
            {
                opponents = HistoryDisplay.AddComputer(game.Opponents, Strings.History_ComputerOpponent);
            }
            else
            {
                opponents = HistoryDisplay.ChooseOpponents(game.Opponents, Strings.History_GuestOpponent);
            }

            return opponents;
        }

        private static string ReadScore(GameHistoryEntry game)
        {
            string score = game.OwnScore.ToString();

            if (HistoryDisplay.HasRegisteredOpponents(game.Opponents))
            {
                score = string.Format(Strings.History_ScoreFormat, game.OwnScore, game.BestOpponentScore);
            }

            return score;
        }

        private async void ScorecardButton_Click(object sender, RoutedEventArgs e)
        {
            var historyRow = (HistoryRow)((FrameworkElement)sender).DataContext;

            await GatewayCallRunner.RunAsync(this, _logger, () => ShowScorecardsAsync(historyRow.GameId));
        }

        private async Task ShowScorecardsAsync(int gameId)
        {
            List<SavedScorecard> scorecards = await _gateway.GetGameScorecardsAsync(_session.SessionToken, gameId);
            var scorecardsWindow = new GameScorecardsWindow(scorecards)
            {
                Owner = this
            };

            scorecardsWindow.ShowDialog();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _session.Services.Windows.CreateMenu(_session));
        }
    }
}
