using YachtDice.GameServiceReference;
using YachtDice.Resources;

namespace YachtDice.Messages
{
    /// <summary>
    /// Chooses the localized name of each box of the scorecard.
    /// </summary>
    public static class CategoryNames
    {
        /// <summary>
        /// Gets the localized name of a box.
        /// </summary>
        /// <param name="category">Box of the scorecard.</param>
        /// <returns>The text to show to the player.</returns>
        public static string GetName(ScoreCategory category)
        {
            string categoryName;

            switch (category)
            {
                case ScoreCategory.Ones:
                    categoryName = Strings.Game_Category_Ones;
                    break;
                case ScoreCategory.Twos:
                    categoryName = Strings.Game_Category_Twos;
                    break;
                case ScoreCategory.Threes:
                    categoryName = Strings.Game_Category_Threes;
                    break;
                case ScoreCategory.Fours:
                    categoryName = Strings.Game_Category_Fours;
                    break;
                case ScoreCategory.Fives:
                    categoryName = Strings.Game_Category_Fives;
                    break;
                case ScoreCategory.Sixes:
                    categoryName = Strings.Game_Category_Sixes;
                    break;
                default:
                    categoryName = GetLowerSectionName(category);
                    break;
            }

            return categoryName;
        }

        private static string GetLowerSectionName(ScoreCategory category)
        {
            string categoryName;

            switch (category)
            {
                case ScoreCategory.FullHouse:
                    categoryName = Strings.Game_Category_FullHouse;
                    break;
                case ScoreCategory.FourOfAKind:
                    categoryName = Strings.Game_Category_FourOfAKind;
                    break;
                case ScoreCategory.LittleStraight:
                    categoryName = Strings.Game_Category_LittleStraight;
                    break;
                case ScoreCategory.BigStraight:
                    categoryName = Strings.Game_Category_BigStraight;
                    break;
                case ScoreCategory.Choice:
                    categoryName = Strings.Game_Category_Choice;
                    break;
                case ScoreCategory.Yacht:
                    categoryName = Strings.Game_Category_Yacht;
                    break;
                default:
                    categoryName = category.ToString();
                    break;
            }

            return categoryName;
        }
    }
}
