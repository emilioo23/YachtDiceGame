using System;
using YachtDice.Resources;
using YachtDice.TwoFactorManagementServiceReference;

namespace YachtDice.Messages
{
    /// <summary>
    /// Writes the sentences of the security of the account that the settings show.
    /// </summary>
    public static class SecuritySummaryTexts
    {
        private const string ReportedLockReason = "Reported";

        /// <summary>
        /// Says when the password changed for the last time, or that it never changed.
        /// </summary>
        /// <param name="summary">Summary that the server sent.</param>
        /// <returns>The sentence in the language of the player.</returns>
        public static string DescribePasswordChange(SecuritySummary summary)
        {
            string description = Strings.Settings_Security_PasswordNeverChanged;

            if (summary.HasPasswordChange)
            {
                string changeDate = FormatDate(summary.LastPasswordChange);
                description = string.Format(Strings.Settings_Security_PasswordChangedFormat, changeDate);
            }

            return description;
        }

        /// <summary>
        /// Says until when the account was locked and why, or nothing if there was no recent lock.
        /// </summary>
        /// <param name="summary">Summary that the server sent.</param>
        /// <returns>The sentence, or an empty text if there was no recent lock.</returns>
        public static string DescribeLock(SecuritySummary summary)
        {
            string description = string.Empty;

            if (summary.HasRecentLock)
            {
                bool isByReports = string.Equals(summary.LockReason, ReportedLockReason, StringComparison.Ordinal);
                string format = isByReports
                    ? Strings.Settings_Security_LockByReportsFormat
                    : Strings.Settings_Security_LockByAttemptsFormat;

                description = string.Format(format, FormatDate(summary.LockedUntil));
            }

            return description;
        }

        private static string FormatDate(DateTime universalDate)
        {
            return universalDate.ToLocalTime().ToString(DisplayFormats.ShortDateTime);
        }
    }
}
