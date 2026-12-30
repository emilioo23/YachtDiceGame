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

        /// <inheritdoc />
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

        /// <inheritdoc />
        public RoomResult Join(string roomCode, string playerName)
        {
            TextGuard.RejectBlank(playerName, nameof(playerName));
            RoomApplicant applicant = CreateApplicant(playerName);

            RoomResult result = ExecuteInRoom(roomCode, room => RoomEntryRules.AddPlayer(room, applicant));

            return result;
        }

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
        public RoomResult Leave(RoomMember member)
        {
            RoomResult result = ExecuteInRoom(member.RoomCode, room => TakeOutPlayer(room, member.PlayerId, false));

            return result;
        }

        /// <inheritdoc />
        public RoomResult Disconnect(RoomMember member)
        {
            RoomResult result = ExecuteInRoom(member.RoomCode, room => TakeOutPlayer(room, member.PlayerId, true));

            return result;
        }

        /// <inheritdoc />
        public RoomResult ForgetAbsentPlayer(RoomMember member)
        {
            RoomResult result = ExecuteInRoom(member.RoomCode, room => ForgetAbsent(room, member.PlayerId));

            return result;
        }

        /// <inheritdoc />
        public RoomResult ForgetAbsentPlayers(string roomCode)
        {
            RoomResult result = ExecuteInRoom(roomCode, ForgetEveryAbsent);

            return result;
        }

        /// <inheritdoc />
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

        /// <inheritdoc />
        public RoomResult StartGame(RoomMember member)
        {
            RoomResult result =
                ExecuteInRoom(member.RoomCode, room => RoomPreparationRules.StartRoomGame(room, member.PlayerId));

            return result;
        }

        /// <inheritdoc />
        public RoomResult SetReady(RoomMember member, bool isReady)
        {
            RoomResult result = ExecuteInRoom(
                member.RoomCode,
                room => RoomPreparationRules.ChangeReady(room, member.PlayerId, isReady));

            return result;
        }

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
        public RoomResult KickPlayer(RoomMember member, string targetPlayerId)
        {
            RoomResult result = ExecuteInRoom(
                member.RoomCode,
                room => RoomHostRules.ExpelPlayer(room, member.PlayerId, targetPlayerId));

            return result;
        }

        /// <inheritdoc />
        public RoomResult TransferHost(RoomMember member, string newHostId)
        {
            RoomResult result =
                ExecuteInRoom(member.RoomCode, room => RoomHostRules.ChangeHost(room, member.PlayerId, newHostId));

            return result;
        }

        /// <inheritdoc />
        public RoomResult AddComputer(RoomMember member, ComputerDifficulty difficulty)
        {
            RoomResult result =
                ExecuteInRoom(member.RoomCode, room => RoomEntryRules.EnterComputer(room, member.PlayerId, difficulty));

            return result;
        }

        /// <inheritdoc />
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
