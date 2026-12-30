using YachtDice.Client.Logic.Game;
using YachtDice.Resources;

namespace YachtDice.Messages
{
    /// <summary>
    /// Writes the place of a player: a medal for the first three places and the number for the others.
    /// </summary>
    public static class RankTexts
    {
        private const int SecondRank = 2;
        private const int ThirdRank = 3;

        /// <summary>
        /// Gets the text of a place.
        /// </summary>
        /// <param name="rank">Place of the player, starting at 1.</param>
        /// <returns>The medal of the place, or its number if it has no medal.</returns>
        public static string GetRankText(int rank)
        {
            string rankText;

            switch (rank)
            {
                case StandingsBuilder.FirstRank:
                    rankText = Strings.Global_SymbolMedalGold;
                    break;
                case SecondRank:
                    rankText = Strings.Global_SymbolMedalSilver;
                    break;
                case ThirdRank:
                    rankText = Strings.Global_SymbolMedalBronze;
                    break;
                default:
                    rankText = rank.ToString();
                    break;
            }

            return rankText;
        }
    }
}
