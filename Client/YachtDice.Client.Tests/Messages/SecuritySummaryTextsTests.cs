using System;
using Xunit;
using YachtDice.Messages;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Client.Tests.Messages
{
    /// <summary>
    /// Sentences about the last change of password and the last lock that the settings show.
    /// </summary>
    public class SecuritySummaryTextsTests
    {
        private const string DateFormat = "g";
        private const string ReportedLockReason = "Reported";
        private const string DailyLockReason = "Daily";

        private static readonly DateTime _sampleDate = new DateTime(2026, 11, 16, 18, 30, 0, DateTimeKind.Utc);

        [Fact]
        public void DescribePasswordChange_NeverChanged_SaysItNeverChanged()
        {
            string textResult = SecuritySummaryTexts.DescribePasswordChange(new SecuritySummary());

            Assert.Equal(Strings.Settings_Security_PasswordNeverChanged, textResult);
        }

        [Fact]
        public void DescribePasswordChange_Changed_ShowsTheDate()
        {
            var summary = new SecuritySummary { HasPasswordChange = true, LastPasswordChange = _sampleDate };
            string textExpected =
                string.Format(Strings.Settings_Security_PasswordChangedFormat, FormatDate(_sampleDate));

            string textResult = SecuritySummaryTexts.DescribePasswordChange(summary);

            Assert.Equal(textExpected, textResult);
        }

        [Fact]
        public void DescribeLock_NoRecentLock_ReturnsAnEmptyText()
        {
            string textResult = SecuritySummaryTexts.DescribeLock(new SecuritySummary());

            Assert.Equal(string.Empty, textResult);
        }

        [Fact]
        public void DescribeLock_LockByReports_SaysThatPlayersReportedTheAccount()
        {
            var summary = new SecuritySummary
            {
                HasRecentLock = true,
                LockedUntil = _sampleDate,
                LockReason = ReportedLockReason
            };
            string textExpected =
                string.Format(Strings.Settings_Security_LockByReportsFormat, FormatDate(_sampleDate));

            string textResult = SecuritySummaryTexts.DescribeLock(summary);

            Assert.Equal(textExpected, textResult);
        }

        [Fact]
        public void DescribeLock_LockByWrongPasswords_SaysThatThereWereFailedAttempts()
        {
            var summary = new SecuritySummary
            {
                HasRecentLock = true,
                LockedUntil = _sampleDate,
                LockReason = DailyLockReason
            };
            string textExpected =
                string.Format(Strings.Settings_Security_LockByAttemptsFormat, FormatDate(_sampleDate));

            string textResult = SecuritySummaryTexts.DescribeLock(summary);

            Assert.Equal(textExpected, textResult);
        }

        private static string FormatDate(DateTime universalDate)
        {
            return universalDate.ToLocalTime().ToString(DateFormat);
        }
    }
}
