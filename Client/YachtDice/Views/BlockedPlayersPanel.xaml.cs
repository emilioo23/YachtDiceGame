using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Actions;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Mapping;
using YachtDice.Models;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// List of the players that the player blocked, with a button to unblock each one. It is empty and has no
    /// header while nobody is blocked.
    /// </summary>
    public partial class BlockedPlayersPanel : UserControl
    {
        private readonly PlayerSession _session;
        private readonly BlockGateway _blockGateway;
        private readonly AppLogger _logger = new AppLogger(typeof(BlockedPlayersPanel));

        /// <summary>
        /// Initializes the panel without players.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="blockGateway">Entry point to the blocks of the server.</param>
        public BlockedPlayersPanel(PlayerSession session, BlockGateway blockGateway)
        {
            InitializeComponent();
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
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
        public async Task LoadAsync()
        {
            List<string> blockedNames = await _blockGateway.GetBlockedPlayersAsync(_session.SessionToken);
            var blockedPresence = new FriendPresence(Strings.Friends_Status_Blocked, false);

            BlockedPlayersList.ItemsSource = FriendItemFactory.Create(blockedNames, blockedPresence);
            BlockedHeaderTextBlock.Visibility = blockedNames.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// Asks the player to confirm and blocks another player.
        /// </summary>
        /// <param name="playerName">Name of the player to block.</param>
        /// <returns>A task that finishes when the player is blocked or the block is cancelled.</returns>
        public async Task ConfirmBlockAsync(string playerName)
        {
            Window owner = Window.GetWindow(this);

            if (CustomDialogWindow.Confirm(owner, string.Format(Strings.Dialogs_BlockPlayer, playerName)))
            {
                await GatewayCallRunner.RunAsync(owner, _logger, () => BlockAsync(playerName));
            }
        }

        private async void UnblockPlayerButton_Click(object sender, RoutedEventArgs e)
        {
            Window owner = Window.GetWindow(this);
            var playerName = (string)((FrameworkElement)sender).Tag;

            if (CustomDialogWindow.Confirm(owner, string.Format(Strings.Dialogs_UnblockPlayer, playerName)))
            {
                await GatewayCallRunner.RunAsync(owner, _logger, () => UnblockAsync(playerName));
            }
        }

        private async Task BlockAsync(string playerName)
        {
            await _blockGateway.BlockPlayerAsync(_session.SessionToken, playerName);
            BlocksChanged?.Invoke();
        }

        private async Task UnblockAsync(string playerName)
        {
            await _blockGateway.UnblockPlayerAsync(_session.SessionToken, playerName);
            BlocksChanged?.Invoke();
        }
    }
}
