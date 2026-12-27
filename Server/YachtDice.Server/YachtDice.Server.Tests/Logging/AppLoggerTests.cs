using System;
using System.Runtime.CompilerServices;
using Xunit;
using YachtDice.Server.Logic.Logging;

namespace YachtDice.Server.Tests.Logging
{
    /// <summary>
    /// The text of an error in the log: what happened, the types of the exceptions and the first 3 levels of the
    /// stack as class and method, nothing else.
    /// </summary>
    public class AppLoggerTests
    {
        private const string Message = "The result of a game could not be saved.";
        private const string SecretPath = "Server/Repository.cs";
        private const string ErrorWithoutCauseExpected =
            "The result of a game could not be saved. Exception: InvalidOperationException.";
        private const string ErrorWithCauseExpected =
            "The result of a game could not be saved. Exception: InvalidOperationException. Cause: ArgumentException.";
        private const string ShortStackExpected =
            ErrorWithoutCauseExpected
            + " Stack: AppLoggerTests.ThrowFailure, AppLoggerTests.CatchShortFailure.";
        private const string LongStackExpected =
            ErrorWithoutCauseExpected
            + " Stack: AppLoggerTests.ThrowFailure, AppLoggerTests.CallFromLevelTwo,"
            + " AppLoggerTests.CallFromLevelThree.";

        [Fact]
        public void Format_ExceptionWithoutCause_WritesWhatHappenedAndTheTypeOfTheException()
        {
            var exception = new InvalidOperationException(SecretPath);

            string textResult = AppLogger.Format(exception, Message);

            Assert.Equal(ErrorWithoutCauseExpected, textResult);
        }

        [Fact]
        public void Format_ExceptionWithCause_WritesTheTypeOfTheOriginalCause()
        {
            var exception = new InvalidOperationException(SecretPath, new ArgumentException(SecretPath));

            string textResult = AppLogger.Format(exception, Message);

            Assert.Equal(ErrorWithCauseExpected, textResult);
        }

        [Fact]
        public void Format_ExceptionWithSeveralLevels_WritesOnlyTheTypeOfTheOriginalCause()
        {
            var exception = new InvalidOperationException(
                SecretPath,
                new FormatException(SecretPath, new ArgumentException(SecretPath)));

            string textResult = AppLogger.Format(exception, Message);

            Assert.Equal(ErrorWithCauseExpected, textResult);
        }

        [Fact]
        public void Format_ExceptionThrownInTwoLevels_WritesBothLevelsWithoutPathsOrLines()
        {
            string textResult = CatchShortFailure();

            Assert.Equal(ShortStackExpected, textResult);
        }

        [Fact]
        public void Format_ExceptionThrownInFourLevels_WritesOnlyTheFirstThreeLevels()
        {
            string textResult = CatchLongFailure();

            Assert.Equal(LongStackExpected, textResult);
        }

        [Fact]
        public void Format_NullException_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => AppLogger.Format(null, Message));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowFailure(bool isFailing)
        {
            if (isFailing)
            {
                throw new InvalidOperationException(SecretPath);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CallFromLevelTwo(bool isFailing)
        {
            ThrowFailure(isFailing);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CallFromLevelThree(bool isFailing)
        {
            CallFromLevelTwo(isFailing);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string CatchShortFailure()
        {
            string logText = string.Empty;

            try
            {
                ThrowFailure(true);
            }
            catch (InvalidOperationException ex)
            {
                logText = AppLogger.Format(ex, Message);
            }

            return logText;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string CatchLongFailure()
        {
            string logText = string.Empty;

            try
            {
                CallFromLevelThree(true);
            }
            catch (InvalidOperationException ex)
            {
                logText = AppLogger.Format(ex, Message);
            }

            return logText;
        }
    }
}
