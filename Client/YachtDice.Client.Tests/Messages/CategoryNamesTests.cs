using Xunit;
using YachtDice.GameServiceReference;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Names of the boxes of the scorecard.
    /// </summary>
    public class CategoryNamesTests
    {
        private const int UnknownCategoryValue = 99;
        private const string UnknownCategoryText = "99";

        [Fact]
        public void GetName_Yacht_ReturnsTheYachtName()
        {
            string categoryNameResult = CategoryNames.GetName(ScoreCategory.Yacht);

            Assert.Equal(Strings.Game_Category_Yacht, categoryNameResult);
        }

        [Fact]
        public void GetName_FullHouse_ReturnsTheFullHouseName()
        {
            string categoryNameResult = CategoryNames.GetName(ScoreCategory.FullHouse);

            Assert.Equal(Strings.Game_Category_FullHouse, categoryNameResult);
        }

        [Fact]
        public void GetName_Ones_ReturnsOnesName()
        {
            string categoryNameResult = CategoryNames.GetName(ScoreCategory.Ones);

            Assert.Equal(Strings.Game_Category_Ones, categoryNameResult);
        }

        [Fact]
        public void GetName_Sixes_ReturnsSixesName()
        {
            string categoryNameResult = CategoryNames.GetName(ScoreCategory.Sixes);

            Assert.Equal(Strings.Game_Category_Sixes, categoryNameResult);
        }

        [Fact]
        public void GetName_LittleStraight_ReturnsLittleStraightName()
        {
            string categoryNameResult = CategoryNames.GetName(ScoreCategory.LittleStraight);

            Assert.Equal(Strings.Game_Category_LittleStraight, categoryNameResult);
        }

        [Fact]
        public void GetName_Choice_ReturnsChoiceName()
        {
            string categoryNameResult = CategoryNames.GetName(ScoreCategory.Choice);

            Assert.Equal(Strings.Game_Category_Choice, categoryNameResult);
        }

        [Fact]
        public void GetName_CategoryOutsideTheList_ReturnsTheNumberOfTheCategory()
        {
            string categoryNameResult = CategoryNames.GetName((ScoreCategory)UnknownCategoryValue);

            Assert.Equal(UnknownCategoryText, categoryNameResult);
        }
    }
}
