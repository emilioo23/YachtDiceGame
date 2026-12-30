using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Mapping;
using YachtDice.Models;
using YachtDice.Resources;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Blocks and unblocks players from the menu and lists the ones that are blocked.
    /// </summary>
    public sealed class BlockedPlayersController : PanelController<BlockedPlayersPanel>
    {
        private readonly BlockGateway _blockGateway;

        /// <summary>
        /// Initializes the controller without a panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="blockGateway">Entry point to the blocks of the server.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public BlockedPlayersController(PlayerSession session, BlockGateway blockGateway)
            : base(session)
        {
            _blockGateway = blockGateway ?? throw new ArgumentNullException(nameof(blockGateway),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Occurs when the player blocks or unblocks someone, because the list of friends may change.
        /// </summary>
        public event Action BlocksChanged;

        /// <summary>
        /// Asks the server for the blocked players and shows them.
        /// </summary>
        /// <returns>A task that finishes when the players are shown.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task LoadAsync()
        {
            List<string> blockedNames = await _blockGateway.GetBlockedPlayersAsync(Session.SessionToken);
            var blockedPresence = new FriendPresence(Strings.Friends_Status_Blocked, false);

            Panel.ShowPlayers(FriendItemFactory.Create(blockedNames, blockedPresence));
        }

        /// <summary>
        /// Asks the player to confirm and blocks another player.
        /// </summary>
        /// <param name="playerName">Name of the player to block.</param>
        /// <returns>A task that finishes when the player is blocked or the block is cancelled.</returns>
        public async Task ConfirmBlockAsync(string playerName)
        {
            if (Confirm(string.Format(Strings.Dialogs_BlockPlayer, playerName)))
            {
                await RunAsync(() => BlockAsync(playerName));
            }
        }

        /// <summary>
        /// Subscribes to the events of the panel.
        /// </summary>
        protected override void SubscribeToPanel()
        {
            Panel.UnblockRequested += HandleUnblockRequested;
        }

        private void HandleUnblockRequested(string playerName)
        {
            if (Confirm(string.Format(Strings.Dialogs_UnblockPlayer, playerName)))
            {
                _ = RunAsync(() => UnblockAsync(playerName));
            }
        }

        private async Task BlockAsync(string playerName)
        {
            await _blockGateway.BlockPlayerAsync(Session.SessionToken, playerName);
            BlocksChanged?.Invoke();
        }

        private async Task UnblockAsync(string playerName)
        {
            await _blockGateway.UnblockPlayerAsync(Session.SessionToken, playerName);
            BlocksChanged?.Invoke();
        }
    }
}
