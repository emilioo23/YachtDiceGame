using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.FriendServiceReference;
using YachtDice.Gateway;
using YachtDice.Mapping;
using YachtDice.Messages;
using YachtDice.Models;
using YachtDice.Resources;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Adds and removes friends from the menu, answers the requests and keeps the list up to date while the
    /// friends connect and disconnect.
    /// </summary>
    public sealed class FriendsController : PanelController<MenuFriendsPanel>
    {
        private readonly FriendGateway _friendGateway;
        private readonly FriendListGateway _friendListGateway;
        private readonly ReceivedInvitationsController _invitations;
        private readonly BlockedPlayersController _blockedPlayers;
        private Dictionary<string, int> _friends = new Dictionary<string, int>();

        /// <summary>
        /// Initializes the controller without a panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <param name="friendGateway">Entry point to the friend requests of the server.</param>
        /// <param name="friendListGateway">Entry point to the friends of the player.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public FriendsController(
            PlayerSession session,
            FriendGateway friendGateway,
            FriendListGateway friendListGateway)
            : base(session)
        {
            _friendGateway = friendGateway ?? throw new ArgumentNullException(nameof(friendGateway),
                LogMessages.NullDependencyMessage);
            _friendListGateway = friendListGateway ?? throw new ArgumentNullException(nameof(friendListGateway),
                LogMessages.NullDependencyMessage);
            _invitations = session.Services.Windows.CreateController<ReceivedInvitationsController>(session);
            _blockedPlayers = session.Services.Windows.CreateController<BlockedPlayersController>(session);
        }

        /// <summary>
        /// Stops updating the friends. The window calls it when it closes.
        /// </summary>
        public void Detach()
        {
            Session.Presence.PlayersChanged -= HandlePlayersChanged;
            Session.Presence.FriendsChanged -= HandleFriendsChanged;
            _blockedPlayers.BlocksChanged -= RefreshFriends;
        }

        /// <summary>
        /// Asks the server for the friends, the requests, the invitations and the blocked players and shows them.
        /// A guest has none, so nothing is asked for a guest.
        /// </summary>
        /// <returns>A task that finishes when everything is shown.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        public async Task LoadAsync()
        {
            if (!Session.IsGuest)
            {
                _friends = await _friendListGateway.GetFriendsAsync(Session.SessionToken, Session.DisplayName);
                List<string> requesterNames = await _friendGateway.GetRequestsAsync(Session.SessionToken);
                var requestPresence = new FriendPresence(Strings.Friends_Status_WantsFriend, false);

                Panel.ShowOwnUsername(await _friendListGateway.GetUsernameAsync(Session.SessionToken));
                Panel.ShowRequests(FriendItemFactory.Create(requesterNames, requestPresence));
                ShowFriends();
                await _invitations.LoadAsync();
                await _blockedPlayers.LoadAsync();
            }
        }

        /// <summary>
        /// Subscribes to the events of the panel and to the changes of the friends.
        /// </summary>
        protected override void SubscribeToPanel()
        {
            _invitations.Attach(Panel.Invitations);
            _blockedPlayers.Attach(Panel.BlockedPlayers);
            _blockedPlayers.BlocksChanged += RefreshFriends;

            Panel.FriendSubmitted += HandleFriendSubmitted;
            Panel.RequestAccepted += HandleRequestAccepted;
            Panel.RequestRejected += HandleRequestRejected;
            Panel.RemoveRequested += HandleRemoveRequested;
            Panel.BlockRequested += HandleBlockRequested;
            Session.Presence.PlayersChanged += HandlePlayersChanged;
            Session.Presence.FriendsChanged += HandleFriendsChanged;
            ShowFriends();
        }

        private void HandlePlayersChanged()
        {
            Panel.Dispatcher.BeginInvoke(new Action(ShowFriends));
        }

        private void HandleFriendsChanged()
        {
            Panel.Dispatcher.BeginInvoke(new Action(RefreshFriends));
        }

        private void RefreshFriends()
        {
            _ = RunAsync(LoadAsync);
        }

        private void ShowFriends()
        {
            List<string> onlineNames = Session.Presence.OnlinePlayers;

            Panel.ShowFriends(
                FriendItemFactory.CreateOnline(_friends, onlineNames),
                FriendItemFactory.CreateOffline(_friends, onlineNames));
        }

        private void HandleFriendSubmitted(string username)
        {
            if (Session.IsGuest)
            {
                ShowMessage(Strings.Friends_Result_GuestNotAllowed);
            }
            else
            {
                _ = SubmitFriendRequestAsync(username);
            }
        }

        private async Task SubmitFriendRequestAsync(string username)
        {
            Panel.SetSending(true);
            await RunAsync(() => SendFriendRequestAsync(username));
            Panel.SetSending(false);
        }

        private async Task SendFriendRequestAsync(string username)
        {
            FriendRequestResultCode result = await _friendGateway.SendRequestAsync(Session.SessionToken, username);

            ShowMessage(FriendRequestMessages.GetMessage(result));

            if (result == FriendRequestResultCode.RequestSent)
            {
                Panel.ClearFriendUsername();
                await LoadAsync();
            }
        }

        private void HandleRequestAccepted(string requesterName)
        {
            _ = AnswerRequestAsync(requesterName, true);
        }

        private void HandleRequestRejected(string requesterName)
        {
            _ = AnswerRequestAsync(requesterName, false);
        }

        private async Task AnswerRequestAsync(string requesterName, bool isAccepted)
        {
            var answer = new FriendRequestAnswer { RequesterName = requesterName, IsAccepted = isAccepted };

            Panel.SetAnswering(true);
            await RunAsync(() => RespondToRequestAsync(answer));
            Panel.SetAnswering(false);
        }

        private async Task RespondToRequestAsync(FriendRequestAnswer answer)
        {
            FriendActionResultCode result = await _friendGateway.RespondAsync(Session.SessionToken, answer);

            if (result == FriendActionResultCode.FriendLimitReached)
            {
                ShowMessage(Strings.Friends_Result_FriendLimitReached);
            }

            await LoadAsync();
        }

        private void HandleRemoveRequested(string friendName)
        {
            if (Confirm(Strings.Dialogs_DeleteFriend))
            {
                _ = RunAsync(() => RemoveFriendAsync(friendName));
            }
        }

        private async Task RemoveFriendAsync(string friendName)
        {
            await _friendGateway.RemoveFriendAsync(Session.SessionToken, friendName);
            await LoadAsync();
        }

        private void HandleBlockRequested(string friendName)
        {
            _ = _blockedPlayers.ConfirmBlockAsync(friendName);
        }
    }
}
