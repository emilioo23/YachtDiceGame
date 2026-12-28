using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Client.Logic.Logging;
using YachtDice.Client.Logic.Rooms;
using YachtDice.Messages;
using YachtDice.Resources;
using YachtDice.RoomServiceReference;

namespace YachtDice.Views
{
    /// <summary>
    /// Tells in the chat of the game who leaves, who comes back and who becomes the host.
    /// </summary>
    internal sealed class RoomPresenceAnnouncer
    {
        private readonly ChatPanel _chat;

        private List<GameParticipant> _presentPlayers;
        private string _hostId;

        /// <summary>
        /// Initializes the announcer with the players who are in the room.
        /// </summary>
        /// <param name="chat">Chat where the notices are shown.</param>
        /// <param name="room">Room when the game starts.</param>
        /// <exception cref="ArgumentNullException">The chat is null.</exception>
        public RoomPresenceAnnouncer(ChatPanel chat, RoomState room)
        {
            _chat = chat ?? throw new ArgumentNullException(nameof(chat), LogMessages.NullDependencyMessage);
            _presentPlayers = ToParticipants(room);
            _hostId = room.HostId;
        }

        /// <summary>
        /// Announces what changed in the room since the last time.
        /// </summary>
        /// <param name="room">Room after the change.</param>
        /// <param name="eventType">What happened in the room.</param>
        public void Announce(RoomState room, RoomEventType eventType)
        {
            List<GameParticipant> currentPlayers = ToParticipants(room);

            foreach (GameParticipant departed in PresenceComparer.FindDeparted(_presentPlayers, currentPlayers))
            {
                _chat.ShowNotice(PresenceMessages.GetDepartureMessage(eventType, departed.Name));
            }

            foreach (GameParticipant arrived in PresenceComparer.FindArrived(_presentPlayers, currentPlayers))
            {
                _chat.ShowNotice(PresenceMessages.GetReturnMessage(arrived.Name));
            }

            _presentPlayers = currentPlayers;
            AnnounceNewHost(room);
        }

        private static List<GameParticipant> ToParticipants(RoomState room)
        {
            return room.Players.Select(player => new GameParticipant(player.Id, player.DisplayName)).ToList();
        }

        private void AnnounceNewHost(RoomState room)
        {
            Func<RoomPlayer, bool> isSameId = player => player.Id == room.HostId;
            RoomPlayer host = room.Players.FirstOrDefault(isSameId);

            if (host != null && room.HostId != _hostId)
            {
                _chat.ShowNotice(string.Format(Strings.Lobby_Chat_NewHost, host.DisplayName));
            }

            _hostId = room.HostId;
        }
    }
}
