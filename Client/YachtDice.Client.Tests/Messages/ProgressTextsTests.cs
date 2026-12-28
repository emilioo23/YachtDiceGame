using Xunit;
using YachtDice.Messages;
using YachtDice.Resources;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Names of the achievements and titles taken from their identifiers.
    /// </summary>
    public class ProgressTextsTests
    {
        private const int FirstWinAchievementId = 2;
        private const int DefaultTitleId = 0;
        private const int UnknownId = 9999;
        private const string AchievementNameKey = "Achievement_2_Name";
        private const string DefaultTitleKey = "Title_0";

        [Fact]
        public void GetAchievementName_ExistingAchievement_ReturnsItsName()
        {
            string achievementNameResult = ProgressTexts.GetAchievementName(FirstWinAchievementId);

            Assert.Equal(Strings.ResourceManager.GetString(AchievementNameKey, Strings.Culture), achievementNameResult);
        }

        [Fact]
        public void GetAchievementName_UnknownAchievement_ReturnsAnEmptyText()
        {
            Assert.Equal(string.Empty, ProgressTexts.GetAchievementName(UnknownId));
        }

        [Fact]
        public void GetAchievementDescription_UnknownAchievement_ReturnsAnEmptyText()
        {
            Assert.Equal(string.Empty, ProgressTexts.GetAchievementDescription(UnknownId));
        }

        [Fact]
        public void GetTitleName_DefaultTitle_ReturnsTheInitialTitle()
        {
            string titleResult = ProgressTexts.GetTitleName(DefaultTitleId);

            Assert.Equal(Strings.ResourceManager.GetString(DefaultTitleKey, Strings.Culture), titleResult);
        }

        [Fact]
        public void GetTitleName_UnknownTitle_ReturnsAnEmptyText()
        {
            Assert.Equal(string.Empty, ProgressTexts.GetTitleName(UnknownId));
        }
    }
}
