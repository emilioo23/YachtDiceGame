using System;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Common;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Lets the players of a room set it up before the game and lets the host start it.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
    public class RoomPreparationService : ServiceBase, Contracts.IRoomPreparationService
    {
        private readonly RoomPreparer _preparer;

        /// <summary>
        /// Initializes a new instance of the RoomPreparationService class.
        /// </summary>
        /// <param name="preparer">Applies the changes and tells the players of the room.</param>
        /// <param name="access">Sessions and accounts that every service shares.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomPreparationService(RoomPreparer preparer, SessionAccess access)
            : base(access)
        {
            _preparer = preparer
                ?? throw new ArgumentNullException(nameof(preparer), LogMessages.RoomPreparationNullDependencyMessage);
        }

        /// <summary>
        /// Changes the options of the room. Only the host can do it, and only before the game starts.
        /// </summary>
        /// <param name="host">Room and identifier of the player who asks for the change.</param>
        /// <param name="settings">New options of the room.</param>
        /// <returns>Outcome of the change.</returns>
        public Contracts.RoomResultCode UpdateRoomSettings(Contracts.RoomMember host, Contracts.RoomSettings settings)
        {
            LogicRooms.RoomMember member = Mapping.RoomMapper.ToLogic(host);
            Contracts.RoomResultCode result = Execute(settings, () => ChangeSettings(member, settings));

            return result;
        }

        /// <summary>
        /// Saves whether the player is ready to start and tells every player of the room.
        /// </summary>
        /// <param name="player">Room and identifier of the player.</param>
        /// <param name="isReady">True if the player is ready.</param>
        /// <returns>Outcome of the change.</returns>
        public Contracts.RoomResultCode SetReady(Contracts.RoomMember player, bool isReady)
        {
            LogicRooms.RoomMember member = Mapping.RoomMapper.ToLogic(player);
            Contracts.RoomResultCode result =
                Execute(player, () => Mapping.RoomMapper.ToResultCode(_preparer.SetReady(member, isReady)));

            return result;
        }

        /// <summary>
        /// Adds a computer player to the room and tells everyone. Only the host can do it, before the game.
        /// </summary>
        /// <param name="host">Room and identifier of the host.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Outcome of the change.</returns>
        public Contracts.RoomResultCode AddComputer(Contracts.RoomMember host, Contracts.ComputerDifficulty difficulty)
        {
            LogicRooms.RoomMember member = Mapping.RoomMapper.ToLogic(host);
            LogicRooms.ComputerDifficulty logicDifficulty =
                Mapping.EnumMapper.Map<Contracts.ComputerDifficulty, LogicRooms.ComputerDifficulty>(difficulty);
            Contracts.RoomResultCode result =
                Execute(host, () => Mapping.RoomMapper.ToResultCode(_preparer.AddComputer(member, logicDifficulty)));

            return result;
        }

        /// <summary>
        /// Starts the game of the room and tells every player. Only the host can do it.
        /// </summary>
        /// <param name="host">Room and identifier of the player who starts the game.</param>
        /// <returns>Outcome of the start.</returns>
        public Contracts.RoomResultCode StartGame(Contracts.RoomMember host)
        {
            LogicRooms.RoomMember member = Mapping.RoomMapper.ToLogic(host);
            Contracts.RoomResultCode result =
                Execute(host, () => Mapping.RoomMapper.ToResultCode(_preparer.StartGame(member)));

            return result;
        }

        private Contracts.RoomResultCode ChangeSettings(LogicRooms.RoomMember member, Contracts.RoomSettings settings)
        {
            LogicRooms.RoomStatus status = _preparer.UpdateSettings(member, Mapping.RoomMapper.ToLogic(settings));

            return Mapping.RoomMapper.ToResultCode(status);
        }
    }
}
