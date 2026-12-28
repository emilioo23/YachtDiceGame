using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Settings;
using YachtDice.GameServiceReference;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Draws the scorecard of the game: one row for each box and one column for each player. It draws the
    /// whole table each time the server sends a new state, so it never keeps points of its own.
    /// </summary>
    internal sealed class ScorecardGrid
    {
        private const int CategoryColumnWidth = 200;
        private const int PlayerColumnWeight = 1;
        private const int LabelPaddingHorizontal = 10;
        private const int LabelPaddingVertical = 8;
        private const int FontSizeSmall = 12;
        private const int FontSizeNormal = 13;
        private const int RowMarginBottom = 2;
        private const int NoPadding = 0;
        private const int FirstPlayerColumn = 1;
        private const double FilledRowOpacity = 0.75;
        private const double PreviewOpacity = 0.6;
        private const double NormalOpacity = 1;
        private const string ResourceBrushText = "BrushText";
        private const string ResourceBrushTextMuted = "BrushTextMuted";
        private const string ResourceBrushCream2 = "BrushCream2";
        private const string ResourceBrushFeltLight = "BrushFeltLight";
        private const string ResourceBrushWood = "BrushWood";

        private readonly Panel _panel;
        private readonly FrameworkElement _resources;
        private readonly GameplaySettings _gameplay;

        /// <summary>
        /// Initializes the scorecard inside a panel.
        /// </summary>
        /// <param name="panel">Panel that receives the rows.</param>
        /// <param name="resources">Element that owns the brushes used by the drawing.</param>
        /// <param name="gameplay">Choices of the player about the help while playing.</param>
        public ScorecardGrid(Panel panel, FrameworkElement resources, GameplaySettings gameplay)
        {
            _panel = panel ?? throw new ArgumentNullException(nameof(panel), LogMessages.NullPanelMessage);
            _resources = resources ?? throw new ArgumentNullException(nameof(resources),
                LogMessages.NullResourcesMessage);
            _gameplay = gameplay ?? throw new ArgumentNullException(nameof(gameplay), LogMessages.NullGameplayMessage);
        }

        /// <summary>
        /// Draws the scorecard again with the state of the game.
        /// </summary>
        /// <param name="state">State of the game that the server sent.</param>
        /// <param name="columns">Players in the order of the columns; the local player goes first.</param>
        /// <param name="onCategoryClick">Work to run when the player clicks a box.</param>
        public void Render(
            GameState state,
            IReadOnlyList<GamePlayer> columns,
            Func<ScoreCategory, Task> onCategoryClick)
        {
            var context = new RenderContext(state, columns, onCategoryClick);

            _panel.Children.Clear();

            foreach (ScoreCategory category in Enum.GetValues(typeof(ScoreCategory)))
            {
                AddCategoryRow(category, context);
                AddMetaRowAfter(category, context);
            }

            AddMetaRow(Strings.Game_Category_YachtBonus, context, card => card.YachtBonus);
            AddMetaRow(Strings.Game_Scorecard_Total, context, card => card.Total);
        }

        private static PlayerScorecard FindCard(GameState state, string playerId)
        {
            Func<PlayerScorecard, bool> isSamePlayerId = card => card.PlayerId == playerId;

            return state.Players.FirstOrDefault(isSamePlayerId) ?? new PlayerScorecard
            {
                Scores = new CategoryScore[] { }
            };
        }

        private static string GetPoints(PlayerScorecard card, ScoreCategory category)
        {
            Func<CategoryScore, bool> isSameCategory = score => score.Category == category;
            CategoryScore categoryScore = card.Scores.FirstOrDefault(isSameCategory);

            string points = string.Empty;

            if (categoryScore != null && categoryScore.IsFilled)
            {
                points = categoryScore.Points.ToString();
            }

            return points;
        }

        private void AddMetaRowAfter(ScoreCategory category, RenderContext context)
        {
            if (category == ScoreCategory.Sixes)
            {
                AddMetaRow(Strings.Game_Category_Sum, context, card => card.UpperSubtotal);
                AddMetaRow(Strings.Game_Category_Bonus, context, card => card.UpperBonus);
            }
        }

        private void AddCategoryRow(ScoreCategory category, RenderContext context)
        {
            string title = CategoryNames.GetName(category);
            Grid rowGrid = CreateRow(title, context.Columns.Count, FindBrush(ResourceBrushCream2));
            bool canPick = context.IsLocalTurn && context.FindOption(category) != null;
            var isFilledByLocal = false;

            for (var playerIndex = 0; playerIndex < context.Columns.Count; playerIndex++)
            {
                GamePlayer player = context.Columns[playerIndex];
                bool isFilled = GetPoints(FindCard(context.State, player.Id), category).Length > 0;

                isFilledByLocal |= player.IsLocalPlayer && isFilled;
                AddCell(
                    rowGrid,
                    CreateCell(GetCellText(player, category, context), player.IsLocalPlayer, canPick),
                    playerIndex);
            }

            rowGrid.Opacity = isFilledByLocal ? FilledRowOpacity : NormalOpacity;
            rowGrid.Cursor = canPick ? Cursors.Hand : Cursors.Arrow;
            rowGrid.MouseLeftButtonUp += async (sender, e) => await context.OnCategoryClick(category);
            _panel.Children.Add(rowGrid);
        }

        private string GetCellText(GamePlayer player, ScoreCategory category, RenderContext context)
        {
            string cellText = GetPoints(FindCard(context.State, player.Id), category);
            ScoreChoice option = context.FindOption(category);
            bool isLocalPlayerTurn = player.IsLocalPlayer && context.IsLocalTurn;
            bool isOpenCell = cellText.Length == 0 && isLocalPlayerTurn;
            bool canPreviewPoints = isOpenCell && option != null && _gameplay.ShowsPotentialPoints;

            if (canPreviewPoints)
            {
                cellText = option.Points.ToString();
            }

            return cellText;
        }

        private void AddMetaRow(string label, RenderContext context, Func<PlayerScorecard, int> readPoints)
        {
            Grid rowGrid = CreateRow(label, context.Columns.Count, FindBrush(ResourceBrushWood));

            ((TextBlock)rowGrid.Children[0]).Foreground = Brushes.White;

            for (var playerIndex = 0; playerIndex < context.Columns.Count; playerIndex++)
            {
                string cellText = readPoints(FindCard(context.State, context.Columns[playerIndex].Id)).ToString();

                AddCell(rowGrid, CreateLabel(cellText, Brushes.White, FontWeights.Bold), playerIndex);
            }

            _panel.Children.Add(rowGrid);
        }

        private Grid CreateRow(string title, int playerCount, Brush background)
        {
            var rowGrid = new Grid
            {
                Background = background,
                Margin = new Thickness(NoPadding, NoPadding, NoPadding, RowMarginBottom)
            };

            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(CategoryColumnWidth) });

            for (var playerIndex = 0; playerIndex < playerCount; playerIndex++)
            {
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = new GridLength(PlayerColumnWeight, GridUnitType.Star)
                });
            }

            var titleTextBlock = new TextBlock
            {
                Text = title,
                FontSize = FontSizeSmall,
                FontWeight = FontWeights.SemiBold,
                Foreground = FindBrush(ResourceBrushText),
                Padding = new Thickness(LabelPaddingHorizontal, LabelPaddingVertical, NoPadding, LabelPaddingVertical),
                VerticalAlignment = VerticalAlignment.Center
            };

            rowGrid.Children.Add(titleTextBlock);

            return rowGrid;
        }

        private TextBlock CreateCell(string cellText, bool isLocalPlayer, bool isPreview)
        {
            Brush foreground = FindBrush(ResourceBrushTextMuted);
            FontWeight weight = FontWeights.Normal;

            if (isLocalPlayer)
            {
                foreground = FindBrush(ResourceBrushFeltLight);
                weight = FontWeights.Bold;
            }

            TextBlock cellTextBlock = CreateLabel(cellText, foreground, weight);

            cellTextBlock.Opacity = isLocalPlayer && isPreview ? PreviewOpacity : NormalOpacity;

            return cellTextBlock;
        }

        private static TextBlock CreateLabel(string text, Brush foreground, FontWeight weight)
        {
            var labelTextBlock = new TextBlock
            {
                Text = text,
                FontSize = FontSizeNormal,
                FontWeight = weight,
                Foreground = foreground,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            return labelTextBlock;
        }

        private static void AddCell(Grid rowGrid, TextBlock cellTextBlock, int playerIndex)
        {
            Grid.SetColumn(cellTextBlock, playerIndex + FirstPlayerColumn);
            rowGrid.Children.Add(cellTextBlock);
        }

        private Brush FindBrush(string resourceKey)
        {
            return (SolidColorBrush)_resources.FindResource(resourceKey);
        }

        private sealed class RenderContext
        {
            /// <summary>
            /// Initializes the context of one render.
            /// </summary>
            /// <param name="state">State of the game that the server sent.</param>
            /// <param name="columns">Players in the order of the columns.</param>
            /// <param name="onClick">Work to run when the player clicks a box.</param>
            public RenderContext(GameState state, IReadOnlyList<GamePlayer> columns, Func<ScoreCategory, Task> onClick)
            {
                State = state ?? throw new ArgumentNullException(nameof(state), LogMessages.NullStateMessage);
                Columns = columns ?? throw new ArgumentNullException(nameof(columns), LogMessages.NullColumnsMessage);
                OnCategoryClick = onClick ?? throw new ArgumentNullException(nameof(onClick),
                    LogMessages.NullOnClickMessage);
                Func<GamePlayer, bool> isLocalCurrentPlayer =
                    player => player.IsLocalPlayer && player.Id == state.CurrentPlayerId;
                IsLocalTurn = columns.Any(isLocalCurrentPlayer)
                    && state.Status == GameStatus.InProgress;
            }

            /// <summary>
            /// Gets the state of the game that the server sent.
            /// </summary>
            public GameState State { get; }

            /// <summary>
            /// Gets the players in the order of the columns.
            /// </summary>
            public IReadOnlyList<GamePlayer> Columns { get; }

            /// <summary>
            /// Gets the work to run when the player clicks a box.
            /// </summary>
            public Func<ScoreCategory, Task> OnCategoryClick { get; }

            /// <summary>
            /// Gets a value indicating whether it is the turn of the player who uses the window.
            /// </summary>
            public bool IsLocalTurn { get; }

            /// <summary>
            /// Finds the points that the current dice give in a box.
            /// </summary>
            /// <param name="category">Box to look for.</param>
            /// <returns>The option of the box, or nothing if the box cannot be used now.</returns>
            public ScoreChoice FindOption(ScoreCategory category)
            {
                Func<ScoreChoice, bool> isSameCategory = choice => choice.Category == category;

                return State.Options.FirstOrDefault(isSameCategory);
            }
        }
    }
}
