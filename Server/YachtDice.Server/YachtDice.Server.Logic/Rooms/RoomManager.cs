using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Avatars;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Moderation;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Keeps the rooms that are alive in the server. The room service, the chat service and the events of the
    /// channels use it at the same time. WCF only serializes the calls of each service, not those of different
    /// services, so every operation takes the lock before it reads or changes a room. A concurrent dictionary
    /// would only protect the list of rooms, not a step such as checking for space and adding the player.
    /// The private steps that receive a room only run while the lock is held.
    /// </summary>
    public class RoomManager : IRoomOperations, IRoomChatRules, IRoomRestorer
    {
        /// <summary>
        /// Minutes that a room waits to start its game when the server does not configure another time.
        /// </summary>
        public const int DefaultWaitingMinutes = 15;

        private const int NoInfractions = 0;

        private readonly IAvatarLookup _avatarLookup;
        private readonly OffensiveWordFilter _wordFilter;
        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, GameRoom> _rooms =
            new Dictionary<string, GameRoom>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes the manager without any room.
        /// </summary>
        /// <param name="avatarLookup">Tells the avatar of each player who enters a room.</param>
        /// <param name="wordFilter">Finds the offensive words in the names of the rooms.</param>
        public RoomManager(IAvatarLookup avatarLookup, OffensiveWordFilter wordFilter)
        {
            _avatarLookup = avatarLookup
                ?? throw new ArgumentNullException(nameof(avatarLookup), LogMessages.RoomNullDependencyMessage);
            _wordFilter = wordFilter
                ?? throw new ArgumentNullException(nameof(wordFilter), LogMessages.RoomNullDependencyMessage);
        }

        /// <summary>
        /// Gets or sets the minutes that a room waits to start its game before it is closed. The server reads it
        /// from its configuration.
        /// </summary>
        public int WaitingMinutes { get; set; } = DefaultWaitingMinutes;

        /// <summary>
        /// Creates a room with a new code and puts the player inside as its host.
        /// </summary>
        /// <param name="hostName">Name that the player who creates the room wants to show.</param>
        /// <returns>The state of the new room and the identifier of the host.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public RoomResult CreateRoom(string hostName)
        {
            TextGuard.RejectBlank(hostName, nameof(hostName));
            RoomApplicant applicant = CreateApplicant(hostName);
            RoomResult result;

            lock (_syncRoot)
            {
                var room = new GameRoom(CreateUniqueCode(), CreateDefaultSettings(), DateTime.UtcNow);
                RoomPlayer host = room.AddPlayer(applicant);

                _rooms[room.Code] = room;
                result = RoomResult.CreateEntered(room.ToDetails(), host.Id);
            }

            return result;
        }

        /// <summary>
        /// Puts the player inside the room that has the code. If another player of the room already uses the
        /// name, a number is added to it. If the game already started, only a player who left it can enter,
        /// and gets the identifier and the avatar from before.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="playerName">Name that the player who enters wants to show.</param>
        /// <returns>Whether the player entered, the state of the room and the identifier of the player.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public RoomResult Join(string roomCode, string playerName)
        {
            TextGuard.RejectBlank(playerName, nameof(playerName));
            RoomApplicant applicant = CreateApplicant(playerName);

            RoomResult result = ExecuteInRoom(roomCode, room => RoomEntryRules.AddPlayer(room, applicant));

            return result;
        }

        /// <summary>
        /// Puts the player inside a room of the list of rooms. A private room also needs its code.
        /// </summary>
        /// <param name="playerName">Name that the player who enters wants to show.</param>
        /// <param name="roomAccess">Room of the list that the player wants to enter and its code.</param>
        /// <returns>Whether the player entered, the state of the room and the identifier of the player.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public RoomResult JoinListed(string playerName, RoomAccess roomAccess)
        {
            TextGuard.RejectBlank(playerName, nameof(playerName));
            RoomApplicant applicant = CreateApplicant(playerName);
            RoomResult result = RoomResult.CreateFailed(RoomStatus.RoomNotFound);

            lock (_syncRoot)
            {
                if (TryGetRoomById(roomAccess.RoomId, out GameRoom gameRoom))
                {
                    string accessCode = NormalizeCode(roomAccess.AccessCode);

                    result = RoomEntryRules.JoinWithAccessCode(gameRoom, applicant, accessCode);
                }
            }

            return result;
        }

        /// <summary>
        /// Gets the rooms that wait for players, public and private, ordered by the name of their host.
        /// </summary>
        /// <returns>A short description of each room whose game did not start.</returns>
        public List<RoomSummary> GetOpenRooms()
        {
            List<RoomSummary> rooms;

            lock (_syncRoot)
            {
                Func<GameRoom, bool> isNotStarted = room => !room.IsStarted;
                rooms = _rooms.Values
                    .Where(isNotStarted)
                    .Select(room => room.ToSummary())
                    .OrderBy(summary => summary.HostName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            return rooms;
        }

        /// <summary>
        /// Looks for a game in progress that the player left and can still join again.
        /// </summary>
        /// <param name="playerName">Name that the player shows.</param>
        /// <returns>The code of the room, or an empty string if the player has no pending game.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public string FindPendingRoomCode(string playerName)
        {
            TextGuard.RejectBlank(playerName, nameof(playerName));
            string roomCode = string.Empty;

            lock (_syncRoot)
            {
                Func<GameRoom, bool> isPendingForPlayer = room => room.IsStarted && room.HasAbsentPlayer(playerName);
                GameRoom pendingRoom = _rooms.Values.FirstOrDefault(isPendingForPlayer);

                if (pendingRoom != null)
                {
                    roomCode = pendingRoom.Code;
                }
            }

            return roomCode;
        }

        /// <summary>
        /// Finds the seats that a person still has in rooms that did not start, such as the seat of a session that
        /// lost the connection before the server noticed it.
        /// </summary>
        /// <param name="playerName">Name that the player shows.</param>
        /// <returns>The room and the identifier of each seat.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public List<RoomMember> FindWaitingSeats(string playerName)
        {
            TextGuard.RejectBlank(playerName, nameof(playerName));
            var seats = new List<RoomMember>();

            lock (_syncRoot)
            {
                foreach (GameRoom room in _rooms.Values)
                {
                    if (!room.IsStarted && room.TryFindPerson(playerName, out RoomPlayer seat))
                    {
                        seats.Add(new RoomMember(room.Code, seat.Id));
                    }
                }
            }

            return seats;
        }

        /// <summary>
        /// Finds the seats that a person has in games in progress, as a player who is connected.
        /// </summary>
        /// <param name="playerName">Name that the player shows.</param>
        /// <returns>The room and the identifier of each seat.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public List<RoomMember> FindGameSeats(string playerName)
        {
            TextGuard.RejectBlank(playerName, nameof(playerName));
            var seats = new List<RoomMember>();

            lock (_syncRoot)
            {
                foreach (GameRoom room in _rooms.Values)
                {
                    if (room.IsStarted && room.TryFindPerson(playerName, out RoomPlayer seat))
                    {
                        seats.Add(new RoomMember(room.Code, seat.Id));
                    }
                }
            }

            return seats;
        }

        /// <summary>
        /// Tells whether two players take part in the same game that is in progress, even if one of them lost the
        /// connection and can still return.
        /// </summary>
        /// <param name="firstName">Name of one of the players.</param>
        /// <param name="secondName">Name of the other player.</param>
        /// <returns><c>true</c> if a room whose game started has both players; a blank name gives
        /// <c>false</c>.</returns>
        public bool ArePlayingTogether(string firstName, string secondName)
        {
            var arePlayingTogether = false;

            if (!string.IsNullOrWhiteSpace(firstName) && !string.IsNullOrWhiteSpace(secondName))
            {
                lock (_syncRoot)
                {
                    Func<GameRoom, bool> hasBoth = room => room.IsStarted
                        && room.HasMemberNamed(firstName)
                        && room.HasMemberNamed(secondName);

                    arePlayingTogether = _rooms.Values.Any(hasBoth);
                }
            }

            return arePlayingTogether;
        }

        /// <summary>
        /// Puts back the room of a game saved before the server stopped, with the same code. Every player who did
        /// not lose starts absent, so the menu offers each one to go back to the game. The method gives each saved
        /// player the identifier that the room and the game use.
        /// </summary>
        /// <param name="savedGame">Saved game.</param>
        /// <param name="details">State of the restored room; the details of an empty room if it was not
        /// restored.</param>
        /// <returns>True if the room was restored; false if a room with that code already exists.</returns>
        /// <exception cref="ArgumentNullException">The saved game is null.</exception>
        public bool TryRestoreRoom(GameSnapshot savedGame, out RoomDetails details)
        {
            if (savedGame == null)
            {
                throw new ArgumentNullException(nameof(savedGame), LogMessages.NullSavedGameMessage);
            }

            GameRoom room = CreateRestoredRoom(savedGame);
            bool isRestored;

            details = RoomDetails.CreateEmpty();

            lock (_syncRoot)
            {
                isRestored = !_rooms.ContainsKey(savedGame.RoomCode);

                if (isRestored)
                {
                    _rooms[savedGame.RoomCode] = room;
                    details = room.ToDetails();
                }
            }

            return isRestored;
        }

        /// <summary>
        /// Takes the player out of the room. If the player was the host, the next player becomes the host. If
        /// the game already started, the player stays as an absent player and can come back. If nobody stays
        /// inside, the room is deleted.
        /// </summary>
        /// <param name="member">Room and identifier of the player who leaves.</param>
        /// <returns>Whether the player was inside and the state of the room after leaving.</returns>
        public RoomResult Leave(RoomMember member)
        {
            RoomResult result = ExecuteInRoom(member.RoomCode, room => TakeOutPlayer(room, member.PlayerId, false));

            return result;
        }

        /// <summary>
        /// Takes out a player whose connection broke. It works like <see cref="Leave"/>, but a game in progress
        /// is kept while a person is absent, even if only computer players are inside, so the player can come
        /// back before the waiting time ends.
        /// </summary>
        /// <param name="member">Room and identifier of the player whose connection broke.</param>
        /// <returns>Whether the player was inside and the state of the room after the loss.</returns>
        public RoomResult Disconnect(RoomMember member)
        {
            RoomResult result = ExecuteInRoom(member.RoomCode, room => TakeOutPlayer(room, member.PlayerId, true));

            return result;
        }

        /// <summary>
        /// Forgets a player who left a game in progress and did not come back in time, so the player cannot
        /// return to that game.
        /// </summary>
        /// <param name="member">Room and identifier of the absent player.</param>
        /// <returns>Whether the room exists and its state.</returns>
        public RoomResult ForgetAbsentPlayer(RoomMember member)
        {
            RoomResult result = ExecuteInRoom(member.RoomCode, room => ForgetAbsent(room, member.PlayerId));

            return result;
        }

        /// <summary>
        /// Forgets every absent player of a room whose game was annulled, so nobody waits to return to it and the
        /// room is deleted when no person is left inside.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>Whether the room exists and its state.</returns>
        public RoomResult ForgetAbsentPlayers(string roomCode)
        {
            RoomResult result = ExecuteInRoom(roomCode, ForgetEveryAbsent);

            return result;
        }

        /// <summary>
        /// Changes the options of the room. Only the host can do it, and only before the game starts.
        /// </summary>
        /// <param name="member">Room and identifier of the player who asks for the change.</param>
        /// <param name="settings">New options of the room.</param>
        /// <returns>Outcome of the change and the state of the room.</returns>
        public RoomResult UpdateSettings(RoomMember member, RoomSettings settings)
        {
            bool hasOffensiveName = settings?.Name != null && _wordFilter.ContainsOffensiveWord(settings.Name);
            RoomResult result = RoomResult.CreateFailed(RoomStatus.OffensiveRoomName);

            if (!hasOffensiveName)
            {
                result = ExecuteInRoom(
                    member.RoomCode,
                    room => RoomPreparationRules.ChangeSettings(room, member.PlayerId, settings));
            }

            return result;
        }

        /// <summary>
        /// Marks the game of the room as started. Only the host can do it and the room needs enough players.
        /// </summary>
        /// <param name="member">Room and identifier of the player who starts the game.</param>
        /// <returns>Outcome of the start and the state of the room.</returns>
        public RoomResult StartGame(RoomMember member)
        {
            RoomResult result =
                ExecuteInRoom(member.RoomCode, room => RoomPreparationRules.StartRoomGame(room, member.PlayerId));

            return result;
        }

        /// <summary>
        /// Saves whether a player is ready to start. It can only change before the game starts.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="isReady">True if the player is ready.</param>
        /// <returns>The new state of the room, or why the change was rejected.</returns>
        public RoomResult SetReady(RoomMember member, bool isReady)
        {
            RoomResult result = ExecuteInRoom(
                member.RoomCode,
                room => RoomPreparationRules.ChangeReady(room, member.PlayerId, isReady));

            return result;
        }

        /// <summary>
        /// Counts one more chat message with offensive words written by a player of a room.
        /// </summary>
        /// <param name="member">Room and identifier of the player who wrote the message.</param>
        /// <returns>
        /// The infractions of the player in the room, or zero if the room or the player do not exist.
        /// </returns>
        public int RegisterChatInfraction(RoomMember member)
        {
            int infractions = NoInfractions;

            lock (_syncRoot)
            {
                bool isInside = TryGetRoom(member.RoomCode, out GameRoom room) && room.HasPlayer(member.PlayerId);

                if (isInside)
                {
                    infractions = room.RegisterChatInfraction(member.PlayerId);
                }
            }

            return infractions;
        }

        /// <summary>
        /// Finds the host of a room.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="host">The host, when the room exists.</param>
        /// <returns>True if the room exists.</returns>
        public bool TryGetHost(string roomCode, out RoomPlayer host)
        {
            var isFound = false;

            host = null;

            lock (_syncRoot)
            {
                if (TryGetRoom(roomCode, out GameRoom room))
                {
                    isFound = room.TryGetPlayer(room.HostId, out host);
                }
            }

            return isFound;
        }

        /// <summary>
        /// Closes the rooms that waited fifteen minutes or more without starting their game.
        /// </summary>
        /// <param name="now">Current moment, in UTC.</param>
        /// <returns>The rooms that were closed, with the players who were inside, or an empty list.</returns>
        public List<RoomDetails> CloseExpiredRooms(DateTime now)
        {
            DateTime oldestAllowed = now.AddMinutes(-WaitingMinutes);
            Func<GameRoom, bool> isExpired = room => !room.IsStarted && room.CreatedAt <= oldestAllowed;
            List<RoomDetails> closedRooms;

            lock (_syncRoot)
            {
                List<GameRoom> expiredRooms = _rooms.Values.Where(isExpired).ToList();

                foreach (GameRoom room in expiredRooms)
                {
                    _rooms.Remove(room.Code);
                }

                closedRooms = expiredRooms.Select(room => room.ToDetails()).ToList();
            }

            return closedRooms;
        }

        /// <summary>
        /// Takes another player out of the room for good, also during the game. Only the host can do it. The
        /// expelled player cannot come back to a game in progress. A computer player is also removed with this
        /// method, but only before the game starts, because the game cannot continue without one of its players.
        /// </summary>
        /// <param name="member">Room and identifier of the host who expels the player.</param>
        /// <param name="targetPlayerId">Identifier of the player to expel.</param>
        /// <returns>Outcome of the expulsion and the state of the room after it.</returns>
        public RoomResult KickPlayer(RoomMember member, string targetPlayerId)
        {
            RoomResult result = ExecuteInRoom(
                member.RoomCode,
                room => RoomHostRules.ExpelPlayer(room, member.PlayerId, targetPlayerId));

            return result;
        }

        /// <summary>
        /// Makes another player of the room the host. Only the current host can do it.
        /// </summary>
        /// <param name="member">Room and identifier of the current host.</param>
        /// <param name="newHostId">Identifier of the player who becomes the host.</param>
        /// <returns>Outcome of the change and the state of the room after it.</returns>
        public RoomResult TransferHost(RoomMember member, string newHostId)
        {
            RoomResult result =
                ExecuteInRoom(member.RoomCode, room => RoomHostRules.ChangeHost(room, member.PlayerId, newHostId));

            return result;
        }

        /// <summary>
        /// Adds a computer player to the room. Only the host can do it, before the game starts and while the
        /// room has free places. The computer player is always ready.
        /// </summary>
        /// <param name="member">Room and identifier of the host.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Outcome of the change and the state of the room after it.</returns>
        public RoomResult AddComputer(RoomMember member, ComputerDifficulty difficulty)
        {
            RoomResult result =
                ExecuteInRoom(member.RoomCode, room => RoomEntryRules.EnterComputer(room, member.PlayerId, difficulty));

            return result;
        }

        /// <summary>
        /// Looks for a player inside a room.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="player">The player, or null if the room does not exist or the player is not inside.</param>
        /// <returns>True if the room exists and the player is inside.</returns>
        public bool TryGetPlayer(RoomMember member, out RoomPlayer player)
        {
            var isFound = false;

            player = null;

            lock (_syncRoot)
            {
                if (TryGetRoom(member.RoomCode, out GameRoom room))
                {
                    isFound = room.TryGetPlayer(member.PlayerId, out player);
                }
            }

            return isFound;
        }

        private static string NormalizeCode(string roomCode)
        {
            return (roomCode ?? string.Empty).Trim();
        }

        private static RoomSettings CreateDefaultSettings()
        {
            var settings = new RoomSettings
            {
                MaxPlayers = RoomPreparationRules.MaxCapacity,
                IsPrivate = true,
                Speed = GameSpeed.Normal
            };

            return settings;
        }

        private RoomResult ForgetEveryAbsent(GameRoom room)
        {
            room.ForgetAbsentPlayers();
            DeleteIfEmpty(room, true);

            return RoomResult.CreateSucceeded(room.ToDetails());
        }

        private RoomResult ForgetAbsent(GameRoom room, string playerId)
        {
            room.ForgetAbsentPlayer(playerId);
            DeleteIfEmpty(room, true);

            return RoomResult.CreateSucceeded(room.ToDetails());
        }

        private static void RemoveOrMarkAbsent(GameRoom room, string playerId)
        {
            if (room.IsStarted)
            {
                room.MarkAbsent(playerId);
            }
            else
            {
                room.RemovePlayer(playerId);
            }
        }

        private GameRoom CreateRestoredRoom(GameSnapshot savedGame)
        {
            var room = new GameRoom(savedGame.RoomCode, savedGame.Settings, DateTime.UtcNow) { IsStarted = true };

            foreach (PlayerSnapshot player in savedGame.Players)
            {
                if (!player.HasForfeited)
                {
                    room.AddAbsentPlayer(CreateApplicant(player.Name), player.PlayerId);
                }
            }

            return room;
        }

        private RoomApplicant CreateApplicant(string playerName)
        {
            string trimmedName = playerName.Trim();

            int avatarId = _avatarLookup.GetAvatarId(trimmedName);
            int level = _avatarLookup.GetLevel(trimmedName);

            return new RoomApplicant(playerName, avatarId, level);
        }

        private RoomResult ExecuteInRoom(string roomCode, Func<GameRoom, RoomResult> roomAction)
        {
            RoomResult result = RoomResult.CreateFailed(RoomStatus.RoomNotFound);

            lock (_syncRoot)
            {
                if (TryGetRoom(roomCode, out GameRoom room))
                {
                    result = roomAction(room);
                }
            }

            return result;
        }

        private RoomResult TakeOutPlayer(GameRoom room, string playerId, bool isConnectionLoss)
        {
            RoomResult result = RoomResult.CreateFailed(RoomStatus.RoomNotFound);

            if (room.HasPlayer(playerId))
            {
                bool isHostLeaving = room.IsHost(playerId);

                RemoveOrMarkAbsent(room, playerId);
                DeleteIfEmpty(room, isConnectionLoss);

                RoomDetails details = room.ToDetails();

                result = RoomResult.CreateLeft(details, isHostLeaving && !details.IsEmpty);
            }

            return result;
        }

        private bool TryGetRoomById(string roomId, out GameRoom room)
        {
            room = _rooms.Values.FirstOrDefault(
                candidate => string.Equals(candidate.Id, roomId, StringComparison.Ordinal));

            return room != null;
        }

        private bool TryGetRoom(string roomCode, out GameRoom room)
        {
            return _rooms.TryGetValue(NormalizeCode(roomCode), out room);
        }

        private void DeleteIfEmpty(GameRoom room, bool shouldKeepForReturn)
        {
            bool isWaitingForReturn = shouldKeepForReturn && room.IsStarted && room.HasAbsentPeople;

            if (!room.HasPeople && !isWaitingForReturn)
            {
                _rooms.Remove(room.Code);
            }
        }

        private string CreateUniqueCode()
        {
            string roomCode;

            do
            {
                roomCode = RoomCodeGenerator.Create();
            }
            while (_rooms.ContainsKey(roomCode));

            return roomCode;
        }
    }
}
