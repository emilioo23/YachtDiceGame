using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using YachtDice.Server.Logic.Game;

namespace YachtDice.Server.Tests.Game
{
    /// <summary>
    /// Scorecard of a player: open boxes, bonuses and the Joker rule.
    /// </summary>
    public class ScoreCardTests
    {
        private const int NoCombinationChoicePoints = 16;
        private const int NoPoints = 0;
        private const int NoOpenCategories = 0;
        private const int UpperBonusThreshold = 63;
        private const int UpperBonusPoints = 35;
        private const int TotalWithUpperBonus = 98;
        private const int UpperSubtotalWithTwoSixes = 57;
        private const int YachtBonusPoints = 100;
        private const int YachtPoints = 50;
        private const int OneYachtBonus = 1;
        private const int YachtOfSixesSixesPoints = 30;
        private const int TotalWithYachtBonus = 180;
        private const int OpenCategoriesAfterOneScore = 11;
        private const int YachtOfFoursPoints = 20;
        private const int BigStraightPoints = 30;
        private const int OpenLowerBoxesWithJoker = 5;
        private const int OpenUpperBoxesWithJoker = 5;

        private static readonly int[] _yachtOfFours = { 4, 4, 4, 4, 4 };
        private static readonly int[] _yachtOfSixes = { 6, 6, 6, 6, 6 };
        private static readonly int[] _noCombination = { 1, 2, 3, 4, 6 };
        private static readonly int[] _threeOnes = { 1, 1, 1, 2, 3 };
        private static readonly int[] _threeTwos = { 2, 2, 2, 3, 4 };
        private static readonly int[] _threeThrees = { 3, 3, 3, 1, 2 };
        private static readonly int[] _threeFours = { 4, 4, 4, 1, 2 };
        private static readonly int[] _threeFives = { 5, 5, 5, 1, 2 };
        private static readonly int[] _threeSixes = { 6, 6, 6, 1, 2 };
        private static readonly int[] _twoSixes = { 6, 6, 1, 2, 3 };

        [Fact]
        public void Score_OpenCategory_WritesThePointsAndAddsThemToTheTotal()
        {
            ScoreCard card = CreateCard();
            var scoreExpected = new
            {
                Status = GameActionStatus.Success,
                Points = NoCombinationChoicePoints,
                Total = NoCombinationChoicePoints
            };

            GameActionStatus status = card.Score(ScoreCategory.Choice, _noCombination);

            var scoreResult = new { Status = status, Points = card.GetScore(ScoreCategory.Choice), card.Total };
            Assert.Equal(scoreExpected, scoreResult);
        }

        [Fact]
        public void Score_CategoryAlreadyFilled_ReturnsCategoryFilledAndKeepsThePoints()
        {
            ScoreCard card = CreateCard();
            card.Score(ScoreCategory.Choice, _noCombination);
            var scoreExpected = new { Status = GameActionStatus.CategoryFilled, Points = NoCombinationChoicePoints };

            GameActionStatus status = card.Score(ScoreCategory.Choice, _yachtOfSixes);

            var scoreResult = new { Status = status, Points = card.GetScore(ScoreCategory.Choice) };
            Assert.Equal(scoreExpected, scoreResult);
        }

        [Fact]
        public void GetScore_OpenCategory_ReturnsZeroAndKeepsItOpen()
        {
            ScoreCard card = CreateCard();
            var categoryExpected = new { Points = NoPoints, IsFilled = false };

            var categoryResult = new
            {
                Points = card.GetScore(ScoreCategory.Sixes),
                IsFilled = card.IsFilled(ScoreCategory.Sixes)
            };

            Assert.Equal(categoryExpected, categoryResult);
        }

        [Fact]
        public void Score_ZeroPoints_StillFillsTheCategory()
        {
            ScoreCard card = CreateCard();
            var categoryExpected = new { IsFilled = true, Points = NoPoints };

            card.Score(ScoreCategory.Yacht, _noCombination);

            var categoryResult = new
            {
                IsFilled = card.IsFilled(ScoreCategory.Yacht),
                Points = card.GetScore(ScoreCategory.Yacht)
            };
            Assert.Equal(categoryExpected, categoryResult);
        }

        [Fact]
        public void UpperBonus_UpperSectionReachesSixtyThree_AddsThirtyFivePoints()
        {
            ScoreCard cardResult = CreateCard();
            var cardExpected = new
            {
                UpperSubtotal = UpperBonusThreshold,
                UpperBonus = UpperBonusPoints,
                Total = TotalWithUpperBonus
            };

            ScoreThreeOfEachUpperValue(cardResult);

            Assert.Equivalent(cardExpected, cardResult);
        }

        [Fact]
        public void UpperBonus_UpperSectionBelowSixtyThree_IsZero()
        {
            ScoreCard fewerSixesResult = CreateCard();
            var cardExpected = new { UpperSubtotal = UpperSubtotalWithTwoSixes, UpperBonus = NoPoints };

            ScoreUpperWithTwoSixes(fewerSixesResult);

            Assert.Equivalent(cardExpected, fewerSixesResult);
        }

        [Fact]
        public void YachtBonus_SecondYachtAfterFiftyPoints_AddsOneHundred()
        {
            ScoreCard card = CreateCard();
            card.Score(ScoreCategory.Yacht, _yachtOfFours);
            var bonusExpected = new
            {
                YachtBonus = YachtBonusPoints,
                SixesPoints = YachtOfSixesSixesPoints,
                Total = TotalWithYachtBonus
            };

            card.Score(ScoreCategory.Sixes, _yachtOfSixes);

            var bonusResult = new { card.YachtBonus, SixesPoints = card.GetScore(ScoreCategory.Sixes), card.Total };
            Assert.Equal(bonusExpected, bonusResult);
        }

        [Fact]
        public void YachtBonus_YachtBoxWithZeroPoints_DoesNotAddTheBonus()
        {
            ScoreCard card = CreateCard();
            card.Score(ScoreCategory.Yacht, _noCombination);

            card.Score(ScoreCategory.Sixes, _yachtOfSixes);

            Assert.Equal(0, card.YachtBonus);
        }

        [Fact]
        public void YachtBonus_YachtWhileTheYachtBoxIsOpen_DoesNotAddTheBonus()
        {
            ScoreCard card = CreateCard();

            card.Score(ScoreCategory.Choice, _yachtOfSixes);

            Assert.Equal(0, card.YachtBonus);
        }

        [Fact]
        public void GetOptions_NoYacht_ReturnsEveryOpenCategory()
        {
            ScoreCard card = CreateCard();
            card.Score(ScoreCategory.Choice, _noCombination);
            var optionsExpected = new { OptionCount = OpenCategoriesAfterOneScore, OffersChoice = false };

            IReadOnlyList<ScoreEntry> options = card.GetOptions(_noCombination);
            Func<ScoreEntry, bool> isSameCategory = option => option.Category == ScoreCategory.Choice;

            var optionsResult = new
            {
                OptionCount = options.Count,
                OffersChoice = options.Any(isSameCategory)
            };
            Assert.Equal(optionsExpected, optionsResult);
        }

        [Fact]
        public void GetOptions_JokerWithMatchingUpperBoxOpen_ReturnsOnlyThatBox()
        {
            ScoreCard card = CreateCard();
            card.Score(ScoreCategory.Yacht, _yachtOfSixes);
            ScoreEntry[] optionsExpected = { new ScoreEntry(ScoreCategory.Fours, YachtOfFoursPoints) };

            IReadOnlyList<ScoreEntry> optionsResult = card.GetOptions(_yachtOfFours);

            Assert.Equivalent(optionsExpected, optionsResult);
        }

        [Fact]
        public void GetOptions_JokerWithMatchingUpperBoxFilled_ReturnsOnlyOpenLowerBoxes()
        {
            ScoreCard card = CreateCard();
            card.Score(ScoreCategory.Yacht, _yachtOfSixes);
            card.Score(ScoreCategory.Fours, _noCombination);
            var optionsExpected = new
            {
                OffersUpperBox = false,
                OptionCount = OpenLowerBoxesWithJoker,
                BigStraightPoints,
                ChoicePoints = YachtOfFoursPoints
            };

            IReadOnlyList<ScoreEntry> options = card.GetOptions(_yachtOfFours);

            var optionsResult = new
            {
                OffersUpperBox =
                    options.Any(option => ScoreCalculator.IsUpper(option.Category)),
                OptionCount = options.Count,
                BigStraightPoints = FindOption(options, ScoreCategory.BigStraight).Points,
                ChoicePoints = FindOption(options, ScoreCategory.Choice).Points
            };
            Assert.Equal(optionsExpected, optionsResult);
        }

        [Fact]
        public void GetOptions_JokerWithLowerSectionFull_ReturnsOpenUpperBoxesWithZeroPoints()
        {
            ScoreCard card = CreateCard();
            FillLowerSection(card);
            card.Score(ScoreCategory.Fours, _noCombination);
            var optionsExpected = new { OptionCount = OpenUpperBoxesWithJoker, IsAllUpper = true, HasOnlyZeros = true };

            IReadOnlyList<ScoreEntry> options = card.GetOptions(_yachtOfFours);
            Func<ScoreEntry, bool> hasNoPoints = option => option.Points == NoPoints;

            var optionsResult = new
            {
                OptionCount = options.Count,
                IsAllUpper =
                    options.All(option => ScoreCalculator.IsUpper(option.Category)),
                HasOnlyZeros = options.All(hasNoPoints)
            };
            Assert.Equal(optionsExpected, optionsResult);
        }

        [Fact]
        public void Score_JokerInABoxThatTheRuleDoesNotAllow_ReturnsCategoryNotAllowedAndKeepsTheBoxOpen()
        {
            ScoreCard card = CreateCard();
            card.Score(ScoreCategory.Yacht, _yachtOfSixes);
            var scoreExpected = new { Status = GameActionStatus.CategoryNotAllowed, IsFilled = false };

            GameActionStatus status = card.Score(ScoreCategory.Choice, _yachtOfFours);

            var scoreResult = new { Status = status, IsFilled = card.IsFilled(ScoreCategory.Choice) };
            Assert.Equal(scoreExpected, scoreResult);
        }

        [Fact]
        public void IsComplete_AllCategoriesFilled_ReturnsTrueWithoutOpenCategories()
        {
            ScoreCard card = CreateCard();
            var completionExpected = new { IsComplete = true, OpenCategoryCount = NoOpenCategories };

            foreach (ScoreCategory category in ScoreCalculator.All)
            {
                card.Score(category, _noCombination);
            }

            var completionResult = new { card.IsComplete, OpenCategoryCount = card.GetOpenCategories().Count };
            Assert.Equal(completionExpected, completionResult);
        }

        [Fact]
        public void IsComplete_SomeCategoryOpen_ReturnsFalse()
        {
            ScoreCard card = CreateCard();

            card.Score(ScoreCategory.Choice, _noCombination);

            Assert.False(card.IsComplete);
        }

        [Fact]
        public void Restore_SavedBoxAndAYachtBonus_AddsThemToTheTotal()
        {
            ScoreCard card = CreateCard();
            var savedBoxes = new[] { new ScoreEntry(ScoreCategory.Yacht, true, YachtPoints) };

            card.Restore(savedBoxes, OneYachtBonus);

            Assert.Equal(YachtPoints + YachtBonusPoints, card.Total);
        }

        [Fact]
        public void Restore_NullBoxes_ThrowsArgumentNullException()
        {
            ScoreCard card = CreateCard();

            Assert.Throws<ArgumentNullException>(() => card.Restore(null, OneYachtBonus));
        }

        private static ScoreCard CreateCard()
        {
            return new ScoreCard(new ScoreCalculator());
        }

        private static ScoreEntry FindOption(IEnumerable<ScoreEntry> options, ScoreCategory category)
        {
            Func<ScoreEntry, bool> isSameCategory = option => option.Category == category;

            return options.Single(isSameCategory);
        }

        private static void ScoreThreeOfEachUpperValue(ScoreCard card)
        {
            ScoreOnesToFives(card);
            card.Score(ScoreCategory.Sixes, _threeSixes);
        }

        private static void ScoreUpperWithTwoSixes(ScoreCard card)
        {
            ScoreOnesToFives(card);
            card.Score(ScoreCategory.Sixes, _twoSixes);
        }

        private static void ScoreOnesToFives(ScoreCard card)
        {
            card.Score(ScoreCategory.Ones, _threeOnes);
            card.Score(ScoreCategory.Twos, _threeTwos);
            card.Score(ScoreCategory.Threes, _threeThrees);
            card.Score(ScoreCategory.Fours, _threeFours);
            card.Score(ScoreCategory.Fives, _threeFives);
        }

        private static void FillLowerSection(ScoreCard card)
        {
            card.Score(ScoreCategory.Yacht, _yachtOfSixes);
            card.Score(ScoreCategory.FullHouse, _noCombination);
            card.Score(ScoreCategory.FourOfAKind, _noCombination);
            card.Score(ScoreCategory.LittleStraight, _noCombination);
            card.Score(ScoreCategory.BigStraight, _noCombination);
            card.Score(ScoreCategory.Choice, _noCombination);
        }
    }
}
