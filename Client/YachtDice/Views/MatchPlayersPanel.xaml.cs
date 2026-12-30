using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using YachtDice.Actions;
using YachtDice.Client.Logic.Logging;
using YachtDice.Models;
using YachtDice.Resources;
using YachtDice.RoomServiceReference;

namespace YachtDice.Views
{
    /// <summary>
    /// Buttons of the game that act on another player: anyone with an account can report a player and only the
    /// host can expel one.
    /// </summary>
    public partial class MatchPlayersPanel : UserControl
    {
        private const int NoCandidates = 0;
        private const int NoText = 0;
        private const string AccessKeyMark = "_";
        private const string EscapedAccessKeyMark = "__";

        private readonly PlayerSession _session;
        private readonly RoomActions _actions;

        private IReadOnlyList<GamePlayer> _players = new List<GamePlayer>();
        private RoomMember _member;

        /// <summary>
        /// Initializes the panel without players.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="actions">What the player can ask the server to do in the room.</param>
        public MatchPlayersPanel(PlayerSession session, RoomActions actions)
        {
            InitializeComponent();
            _session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _actions = actions ?? throw new ArgumentNullException(nameof(actions), LogMessages.NullDependencyMessage);
            ReportPlayerButton.Visibility = session.IsGuest ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// Saves the players who can be reported or expelled.
        /// </summary>
        /// <param name="players">Players of the game.</param>
        public void ShowPlayers(IReadOnlyList<GamePlayer> players)
        {
            _players = players;
        }

        /// <summary>
        /// Lets the player expel others only while the player is the host.
        /// </summary>
        /// <param name="member">Room and identifier of the player who sees the panel.</param>
        /// <param name="isHost">True if the player is the host of the room.</param>
        public void ShowHostControls(RoomMember member, bool isHost)
        {
            _member = member;
            KickPlayerButton.Visibility = isHost ? Visibility.Visible : Visibility.Collapsed;
        }

        private void KickPlayerButton_Click(object sender, RoutedEventArgs e)
        {
            Func<GamePlayer, bool> isActiveOpponent =
                player => !player.IsLocalPlayer && !player.HasLeft && !player.IsComputer;
            List<GamePlayer> candidates = _players
                .Where(isActiveOpponent)
                .ToList();

            if (candidates.Count == NoCandidates)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Game_KickNoPlayers);
            }
            else
            {
                ShowPlayerMenu(KickPlayerButton, candidates, KickMenuItem_Click);
            }
        }

        private static void ShowPlayerMenu(
            FrameworkElement anchor,
            IEnumerable<GamePlayer> candidates,
            RoutedEventHandler onChosen)
        {
            var playersContextMenu = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Top };

            foreach (GamePlayer candidate in candidates)
            {
                string visibleName = candidate.Name.Replace(AccessKeyMark, EscapedAccessKeyMark);
                var playerMenuItem = new MenuItem { Header = visibleName, Tag = candidate };
                playerMenuItem.Click += onChosen;
                playersContextMenu.Items.Add(playerMenuItem);
            }

            playersContextMenu.IsOpen = true;
        }

        private void ReportPlayerButton_Click(object sender, RoutedEventArgs e)
        {
            Func<GamePlayer, bool> canBeReported =
                player => !player.IsLocalPlayer && player.IsRegistered && !player.IsComputer;
            List<GamePlayer> candidates = _players
                .Where(canBeReported)
                .ToList();

            if (candidates.Count == NoCandidates)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), Strings.Game_ReportNoPlayers);
            }
            else
            {
                ShowPlayerMenu(ReportPlayerButton, candidates, ReportMenuItem_Click);
            }
        }

        private void ReportMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var reportedPlayer = (GamePlayer)((MenuItem)sender).Tag;
            ReportPlayerWindow reportWindow =
                _session.Services.Windows.Create<ReportPlayerWindow, PlayerSession, string>(
                    _session,
                    reportedPlayer.Name);

            reportWindow.Owner = Window.GetWindow(this);
            reportWindow.ShowDialog();
        }

        private async void KickMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var kickedPlayer = (GamePlayer)((MenuItem)sender).Tag;
            string question = string.Format(Strings.Lobby_ConfirmKick, kickedPlayer.Name);

            if (CustomDialogWindow.Confirm(Window.GetWindow(this), question))
            {
                await KickAsync(kickedPlayer.Id);
            }
        }

        private async Task KickAsync(string targetPlayerId)
        {
            string errorMessage = await _actions.KickPlayerAsync(_member, targetPlayerId);

            if (errorMessage.Length > NoText)
            {
                CustomDialogWindow.ShowMessage(Window.GetWindow(this), errorMessage);
            }
        }
    }
}
