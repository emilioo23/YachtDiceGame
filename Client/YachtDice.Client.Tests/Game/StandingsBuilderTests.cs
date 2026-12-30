using System.Collections.Generic;
using System.Linq;
using Xunit;
using YachtDice.Client.Logic.Game;

namespace YachtDice.Client.Tests.Game
{
    /// <summary>
    /// Final scoreboard of a game: order and places.
    /// </summary>
    public class StandingsBuilderTests
    {
        private const string GabrielId = "gabriel-id";
        private const string EmilioId = "emilio-id";
        private const string DanielId = "daniel-id";
        private const string GabrielName = "gabrielhernandez";
        private const string EmilioName = "Emilio23";
        private const string DanielName = "DanielPL";
        private const int LowTotal = 120;
        private const int MiddleTotal = 150;
        private const int HighTotal = 200;
        private const int TiedTotal = 90;
        private const int FirstPlace = StandingsBuilder.FirstRank;
        private const int SecondPlace = 2;
        private const int ThirdPlace = 3;

        [Fact]
        public void Build_UnsortedPlayers_ReturnsThemFromTheHighestTotal()
        {
            FinalPlace[] entries =
            {
                new FinalPlace(GabrielId, GabrielName, LowTotal),
                new FinalPlace(EmilioId, EmilioName, HighTotal),
                new FinalPlace(DanielId, DanielName, MiddleTotal)
            };
            var standingsExpected = new[]
            {
                new { PlayerId = EmilioId, Rank = FirstPlace },
                new { PlayerId = DanielId, Rank = SecondPlace },
                new { PlayerId = GabrielId, Rank = ThirdPlace }
            };

            IReadOnlyList<FinalPlace> standings = StandingsBuilder.Build(entries);
            var standingsResult = standings.Select(finalPlace => new { finalPlace.PlayerId, finalPlace.Rank });

            Assert.Equal(standingsExpected, standingsResult);
        }

        [Fact]
        public void Build_PlayersWithTheSameTotal_ShareThePlaceAndSkipTheNext()
        {
            FinalPlace[] entries =
            {
                new FinalPlace(GabrielId, GabrielName, HighTotal),
                new FinalPlace(EmilioId, EmilioName, HighTotal),
                new FinalPlace(DanielId, DanielName, MiddleTotal)
            };
            FinalPlace[] standingsExpected =
            {
                new FinalPlace(GabrielId, GabrielName, HighTotal) { Rank = FirstPlace },
                new FinalPlace(EmilioId, EmilioName, HighTotal) { Rank = FirstPlace },
                new FinalPlace(DanielId, DanielName, MiddleTotal) { Rank = ThirdPlace }
            };

            IReadOnlyList<FinalPlace> standingsResult = StandingsBuilder.Build(entries);

            Assert.Equivalent(standingsExpected, standingsResult, strict: true);
        }

        [Fact]
        public void Build_PlayersWithTheSameTotal_KeepTheirOriginalOrder()
        {
            FinalPlace[] entries =
            {
                new FinalPlace(GabrielId, GabrielName, TiedTotal),
                new FinalPlace(EmilioId, EmilioName, TiedTotal)
            };
            var standingsExpected = new[]
            {
                new { PlayerId = GabrielId, Rank = FirstPlace },
                new { PlayerId = EmilioId, Rank = FirstPlace }
            };

            IReadOnlyList<FinalPlace> standings = StandingsBuilder.Build(entries);
            var standingsResult = standings.Select(finalPlace => new { finalPlace.PlayerId, finalPlace.Rank });

            Assert.Equal(standingsExpected, standingsResult);
        }

        [Fact]
        public void Build_PlayerWhoLeftWithMorePoints_GoesAfterThePlayerWhoStayed()
        {
            FinalPlace[] entries =
            {
                new FinalPlace(GabrielId, GabrielName, HighTotal) { HasLeft = true },
                new FinalPlace(EmilioId, EmilioName, LowTotal)
            };
            var standingsExpected = new[]
            {
                new { PlayerId = EmilioId, Rank = FirstPlace },
                new { PlayerId = GabrielId, Rank = SecondPlace }
            };

            IReadOnlyList<FinalPlace> standings = StandingsBuilder.Build(entries);
            var standingsResult = standings.Select(finalPlace => new { finalPlace.PlayerId, finalPlace.Rank });

            Assert.Equal(standingsExpected, standingsResult);
        }

        [Fact]
        public void Build_PlayerWhoLeftWithMorePoints_DoesNotWin()
        {
            FinalPlace[] entries =
            {
                new FinalPlace(GabrielId, GabrielName, HighTotal) { HasLeft = true },
                new FinalPlace(EmilioId, EmilioName, LowTotal)
            };
            var winnersExpected = new[] { EmilioId };

            IReadOnlyList<FinalPlace> standings = StandingsBuilder.Build(entries);
            string[] winnersResult = standings.Where(finalPlace => finalPlace.IsWinner)
                .Select(finalPlace => finalPlace.PlayerId)
                .ToArray();

            Assert.Equal(winnersExpected, winnersResult);
        }

        [Fact]
        public void Build_NoPlayers_ReturnsAnEmptyList()
        {
            IReadOnlyList<FinalPlace> standings = StandingsBuilder.Build(new FinalPlace[0]);

            Assert.Empty(standings);
        }
    }
}
