using Xunit;
using YachtDice.Client.Logic.Players;

namespace YachtDice.Client.Tests.Players
{
    /// <summary>
    /// What the history of games shows when the rivals have a name and when they were guests.
    /// </summary>
    public class HistoryDisplayTests
    {
        private const string OpponentNames = "Gabriel, Carlos";
        private const string GuestText = "Invitado";
        private const string ComputerText = "la computadora";
        private const string NoNames = "";
        private const string OnlySpaces = "   ";
        private const string NameSeparator = ", ";

        [Fact]
        public void ChooseOpponents_NamesOfRegisteredRivals_ReturnsTheNames()
        {
            string textResult = HistoryDisplay.ChooseOpponents(OpponentNames, GuestText);

            Assert.Equal(OpponentNames, textResult);
        }

        [Fact]
        public void ChooseOpponents_EmptyText_ReturnsTheGuestText()
        {
            string textResult = HistoryDisplay.ChooseOpponents(NoNames, GuestText);

            Assert.Equal(GuestText, textResult);
        }

        [Fact]
        public void ChooseOpponents_NullText_ReturnsTheGuestText()
        {
            string textResult = HistoryDisplay.ChooseOpponents(null, GuestText);

            Assert.Equal(GuestText, textResult);
        }

        [Fact]
        public void AddComputer_NoNames_ReturnsOnlyTheComputerText()
        {
            string textResult = HistoryDisplay.AddComputer(NoNames, ComputerText);

            Assert.Equal(ComputerText, textResult);
        }

        [Fact]
        public void AddComputer_NamesOfRegisteredRivals_ReturnsTheNamesFollowedByTheComputer()
        {
            string textResult = HistoryDisplay.AddComputer(OpponentNames, ComputerText);

            Assert.Equal(OpponentNames + NameSeparator + ComputerText, textResult);
        }

        [Fact]
        public void HasRegisteredOpponents_NamesOfRegisteredRivals_ReturnsTrue()
        {
            bool hasOpponents = HistoryDisplay.HasRegisteredOpponents(OpponentNames);

            Assert.True(hasOpponents);
        }

        [Fact]
        public void HasRegisteredOpponents_OnlySpaces_ReturnsFalse()
        {
            bool hasOpponents = HistoryDisplay.HasRegisteredOpponents(OnlySpaces);

            Assert.False(hasOpponents);
        }
    }
}
