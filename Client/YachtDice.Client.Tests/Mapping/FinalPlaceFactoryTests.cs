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
        private const string PlayerId = "player-id";
        private const string PlayerName = "gabrielhernandez";
        private const string GuestName = "Invitado";
        private const int Total = 250;
        private const int Experience = 40;
        private const int UpperSubtotal = 70;
        private const int UpperBonus = 35;
        private const int YachtBonus = 100;

        [Fact]
        public void Create_RegisteredPlayer_CopiesTheScorecardAndMarksTheAccount()
        {
            var players = new[] { new GamePlayer { Id = PlayerId, IsRegistered = true } };
            FinalPlace[] placesExpected = { CreatePlace(PlayerName, true) };

            List<FinalPlace> placesResult = FinalPlaceFactory.Create(CreateState(PlayerName), players);

            Assert.Equivalent(placesExpected, placesResult, strict: true);
        }

        [Fact]
        public void Create_PlayerWhoIsNotConnected_MarksThatThePlayerLeft()
        {
            var players = new[] { new GamePlayer { Id = PlayerId, IsRegistered = true } };
            GameState state = CreateState(PlayerName);
            state.Players[0].IsPresent = false;
            FinalPlace placeExpected = CreatePlace(PlayerName, true);
            placeExpected.HasLeft = true;

            List<FinalPlace> placesResult = FinalPlaceFactory.Create(state, players);

            Assert.Equivalent(new[] { placeExpected }, placesResult, strict: true);
        }

        [Fact]
        public void Create_Guest_DoesNotMarkAnAccount()
        {
            var players = new[] { new GamePlayer { Id = PlayerId, IsRegistered = false } };
            FinalPlace[] placesExpected = { CreatePlace(GuestName, false) };

            List<FinalPlace> placesResult = FinalPlaceFactory.Create(CreateState(GuestName), players);

            Assert.Equivalent(placesExpected, placesResult, strict: true);
        }

        private static GameState CreateState(string playerName)
        {
            var scorecard = new PlayerScorecard
            {
                PlayerId = PlayerId,
                Name = playerName,
                IsPresent = true,
                Total = Total,
                ExperienceGained = Experience,
                UpperSubtotal = UpperSubtotal,
                UpperBonus = UpperBonus,
                YachtBonus = YachtBonus
            };
            var state = new GameState { Players = new[] { scorecard } };

            return state;
        }

        private static FinalPlace CreatePlace(string playerName, bool isRegistered)
        {
            var place = new FinalPlace(PlayerId, playerName, Total)
            {
                IsRegistered = isRegistered,
                ExperienceGained = Experience,
                UpperSubtotal = UpperSubtotal,
                UpperBonus = UpperBonus,
                YachtBonus = YachtBonus
            };

            return place;
        }
    }
}
