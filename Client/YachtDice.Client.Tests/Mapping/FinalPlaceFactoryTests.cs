using System.Collections.Generic;
using Xunit;
using YachtDice.Client.Logic.Game;
using YachtDice.GameServiceReference;
using YachtDice.Mapping;
using YachtDice.Models;

namespace YachtDice.Client.Tests.Mapping
{
    /// <summary>
    /// Places of a finished game created from its scorecards.
    /// </summary>
    public class FinalPlaceFactoryTests
    {
        private const string PlayerId = "ana-id";
        private const string PlayerName = "Ana";
        private const int Total = 250;
        private const int Experience = 40;
        private const int UpperSubtotal = 70;
        private const int UpperBonus = 35;
        private const int YachtBonus = 100;

        private readonly GameState _state = new GameState
        {
            Players = new[]
            {
                new PlayerScorecard
                {
                    PlayerId = PlayerId,
                    Name = PlayerName,
                    Total = Total,
                    ExperienceGained = Experience,
                    UpperSubtotal = UpperSubtotal,
                    UpperBonus = UpperBonus,
                    YachtBonus = YachtBonus
                }
            }
        };

        [Fact]
        public void Create_RegisteredPlayer_CopiesTheScorecardAndMarksTheAccount()
        {
            var players = new[] { new GamePlayer { Id = PlayerId, IsRegistered = true } };
            FinalPlace[] placesExpected = { CreatePlace(true) };

            List<FinalPlace> placesResult = FinalPlaceFactory.Create(_state, players);

            Assert.Equivalent(placesExpected, placesResult, strict: true);
        }

        [Fact]
        public void Create_Guest_DoesNotMarkAnAccount()
        {
            var players = new[] { new GamePlayer { Id = PlayerId, IsRegistered = false } };
            FinalPlace[] placesExpected = { CreatePlace(false) };

            List<FinalPlace> placesResult = FinalPlaceFactory.Create(_state, players);

            Assert.Equivalent(placesExpected, placesResult, strict: true);
        }

        private static FinalPlace CreatePlace(bool isRegistered)
        {
            return new FinalPlace(PlayerId, PlayerName, Total)
            {
                IsRegistered = isRegistered,
                ExperienceGained = Experience,
                UpperSubtotal = UpperSubtotal,
                UpperBonus = UpperBonus,
                YachtBonus = YachtBonus
            };
        }
    }
}
