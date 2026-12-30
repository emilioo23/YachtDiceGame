using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using YachtDice.Actions;
using YachtDice.Client.Logic.Game;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Players;
using YachtDice.Models;
using YachtDice.Navigation;
using YachtDice.PlayerServiceReference;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Window that shows the final scoreboard and the winner when a game ends. A registered player also sees
    /// the experience bar of the level filling with the experience earned in the game.
    /// </summary>
    public partial class ResultsWindow : Window
    {
        private const int SecondPlace = 2;
        private const int ThirdPlace = 3;
        private const int SingleWinner = 1;
        private const double ExperienceDelaySeconds = 0.5;
        private const double ExperienceFillSeconds = 1.4;

        private readonly PlayerSession _session;
        private readonly PlayerOverview _overview;
        private readonly AppLogger _logger = new AppLogger(typeof(ResultsWindow));
        private readonly int _experienceGained;

        /// <summary>
        /// Initializes the results window with the final standings that the server calculated.
        /// </summary>
        /// <param name="session">Session of the player who played the game.</param>
        /// <param name="outcome">Final places and who the local player is.</param>
        /// <param name="overview">What the window shows about the player.</param>
        public ResultsWindow(PlayerSession session, MatchOutcome outcome, PlayerOverview overview)
        {
            if (outcome == null)
            {
                throw new ArgumentNullException(nameof(outcome), LogMessages.NullOutcomeMessage);
            }

            InitializeComponent();
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _overview = overview ?? throw new ArgumentNullException(nameof(overview),
                LogMessages.NullDependencyMessage);
            _experienceGained = FindExperienceGained(outcome.Standings, outcome.PlayerId);
            LanguageSwitcherControl.ReopenWindowFunc =
                () => session.Services.Windows.Create<ResultsWindow, PlayerSession, MatchOutcome>(session, outcome);

            ShowWinner(outcome.Standings);
            Func<FinalPlace, StandingRow> createRow = standing => CreateRow(standing, outcome.PlayerId);
            StandingsItemsControl.ItemsSource = outcome.Standings.Select(createRow).ToList();

            if (!session.IsGuest)
            {
                _ = GatewayCallRunner.RunAsync(this, _logger, ShowExperienceAsync);
            }
        }

        private StandingRow CreateRow(FinalPlace standing, string playerId)
        {
            bool isOpponent = standing.PlayerId != playerId;

            var standingRow = new StandingRow
            {
                PlaceText = GetPlaceText(standing),
                Name = standing.Name,
                Total = standing.Total,
                ExperienceText = string.Format(Strings.Results_ExperienceGainedFormat, standing.ExperienceGained),
                BreakdownText = string.Format(
                    Strings.Results_BreakdownFormat,
                    standing.UpperSubtotal,
                    standing.UpperBonus,
                    standing.LowerTotal,
                    standing.YachtBonus),
                IsWinner = standing.IsWinner,
                CanReport = isOpponent && standing.IsRegistered && !_session.IsGuest
            };

            return standingRow;
        }

        private static int FindExperienceGained(IReadOnlyList<FinalPlace> standings, string playerId)
        {
            Func<FinalPlace, bool> isLocalPlayer = standing => standing.PlayerId == playerId;

            return standings.Where(isLocalPlayer).Select(standing => standing.ExperienceGained).FirstOrDefault();
        }

        private static string GetPlaceText(FinalPlace standing)
        {
            var medals = new Dictionary<int, string>
            {
                { StandingsBuilder.FirstRank, Strings.Global_SymbolMedalGold },
                { SecondPlace, Strings.Global_SymbolMedalSilver },
                { ThirdPlace, Strings.Global_SymbolMedalBronze }
            };
            string placeText;

            if (!medals.TryGetValue(standing.Rank, out placeText))
            {
                placeText = standing.Rank.ToString();
            }

            return placeText;
        }

        private void ShowWinner(IReadOnlyList<FinalPlace> standings)
        {
            List<FinalPlace> winners = standings.Where(standing => standing.IsWinner).ToList();

            if (winners.Count == SingleWinner)
            {
                WinnerTitleTextBlock.Text = string.Format(Strings.Results_TitleWinner, winners[0].Name);
            }
            else
            {
                WinnerTitleTextBlock.Text = Strings.Results_TitleTie;
            }

            int winnerScore = winners.Select(winner => winner.Total).DefaultIfEmpty().Max();

            ScoreSubtitleTextBlock.Text = string.Format(Strings.Results_SubtitleScore, winnerScore);
        }

        private async Task ShowExperienceAsync()
        {
            PlayerProfile profile = await _overview.GetProfileAsync(_session.DisplayName);
            int levelStart = profile.LevelStartExperience;
            int nextLevelStart = profile.NextLevelExperience;
            int experienceBefore = profile.Experience - _experienceGained;
            double startFraction = LevelProgress.GetFraction(experienceBefore, levelStart, nextLevelStart);
            double endFraction = LevelProgress.GetFraction(profile.Experience, levelStart, nextLevelStart);
            bool isNewLevel = LevelProgress.IsNewLevel(profile.Experience, _experienceGained, levelStart);

            LevelTextBlock.Text = string.Format(Strings.Results_LevelFormat, profile.Level);
            ExperienceProgressTextBlock.Text = string.Format(
                Strings.Results_ExperienceProgressFormat,
                profile.Experience,
                nextLevelStart);
            LevelUpTextBlock.Visibility = isNewLevel ? Visibility.Visible : Visibility.Collapsed;
            ExperiencePanel.Visibility = Visibility.Visible;

            AnimateExperienceBar(startFraction, endFraction);
            await _overview.ShowNewAchievementsAsync(_session);
        }

        private void AnimateExperienceBar(double startFraction, double endFraction)
        {
            var fill = new DoubleAnimation(startFraction, endFraction, TimeSpan.FromSeconds(ExperienceFillSeconds))
            {
                BeginTime = TimeSpan.FromSeconds(ExperienceDelaySeconds),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            ExperienceFillScale.ScaleX = startFraction;
            ExperienceFillScale.BeginAnimation(ScaleTransform.ScaleXProperty, fill);
        }

        private void ReportButton_Click(object sender, RoutedEventArgs e)
        {
            var standingRow = (StandingRow)((FrameworkElement)sender).DataContext;
            ReportPlayerWindow reportWindow =
                _session.Services.Windows.Create<ReportPlayerWindow, PlayerSession, string>(
                    _session,
                    standingRow.Name);

            reportWindow.Owner = this;
            reportWindow.ShowDialog();
        }

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            WindowNavigator.SwitchTo(this, _session.Services.Windows.CreateMenu(_session));
        }

        private async void NewGameButton_Click(object sender, RoutedEventArgs e)
        {
            var newGameButton = (Button)sender;

            newGameButton.IsEnabled = false;
            await LobbyNavigator.CreateRoomAndOpenAsync(this, _session);
            newGameButton.IsEnabled = true;
        }
    }
}
