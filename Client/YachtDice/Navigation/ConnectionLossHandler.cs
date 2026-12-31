using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using YachtDice.Client.Logic.Connection;
using YachtDice.Client.Logic.Logging;
using YachtDice.Composition;
using YachtDice.Gateway;
using YachtDice.Messages;
using YachtDice.Resources;
using YachtDice.Views;

namespace YachtDice.Navigation
{
    /// <summary>
    /// Tells the player that the connection with the server was lost, or that the account logged in on another
    /// computer, and takes them back to the login window without waiting for the server. Several connections can
    /// break together, but the player is told once.
    /// While a match is open, the window can register a recovery: the player goes back to the login window
    /// only if the recovery does not get the connection back. The application has one instance, shared by the
    /// windows through <see cref="ClientServices"/>.
    /// </summary>
    public sealed class ConnectionLossHandler
    {
        private readonly ConnectionLossGate _gate = new ConnectionLossGate();
        private readonly ConnectionLossGate _recoveryGate = new ConnectionLossGate();
        private readonly ClientServices _services;
        private Func<Task<bool>> _recoverConnection;

        /// <summary>
        /// Initializes the handler of the lost connections.
        /// </summary>
        /// <param name="services">Shared components that the login window needs when the player goes back.</param>
        public ConnectionLossHandler(ClientServices services)
        {
            _services = services ?? throw new ArgumentNullException(nameof(services), LogMessages.NullServicesMessage);
        }

        /// <summary>
        /// Occurs when every open window is about to be closed because the player goes back to the login window.
        /// A window that asks the player before closing uses it to close without asking.
        /// </summary>
        public event Action ReturningToLogin;

        /// <summary>
        /// Gets or sets the situation of the player, which decides the message shown when the connection is lost.
        /// The menu, the entrance to a room and the end of a game set it.
        /// </summary>
        public ConnectionLossSituation Situation { get; set; }

        /// <summary>
        /// Registers what to do when the connection is lost before sending the player to the login window.
        /// Only one recovery can be registered, the one of the window that is open.
        /// </summary>
        /// <param name="recoverConnection">Tries to get the connection back; it tells whether it worked.</param>
        public void UseRecovery(Func<Task<bool>> recoverConnection)
        {
            _recoverConnection = recoverConnection;
        }

        /// <summary>
        /// Removes the recovery, unless another window already registered its own one.
        /// </summary>
        /// <param name="recoverConnection">The recovery that the window registered before.</param>
        public void ReleaseRecovery(Func<Task<bool>> recoverConnection)
        {
            if (_recoverConnection == recoverConnection)
            {
                _recoverConnection = null;
            }
        }

        /// <summary>
        /// Starts to listen to a connection. When it is lost, the player goes back to the login window. Listening
        /// twice to the same connection has no extra effect.
        /// </summary>
        /// <param name="source">Connection to listen to.</param>
        public void Watch(IConnectionLossSource source)
        {
            source.ConnectionLost -= HandleConnectionLost;
            source.ConnectionLost += HandleConnectionLost;
        }

        /// <summary>
        /// Starts to listen to the session of the player. When the same account logs in on another computer, the
        /// player is told and goes back to the login window, without trying to recover the connection.
        /// </summary>
        /// <param name="presence">Connection that receives the notice of the server.</param>
        public void WatchSession(PresenceGateway presence)
        {
            presence.SessionReplaced -= HandleSessionReplaced;
            presence.SessionReplaced += HandleSessionReplaced;
        }

        private void HandleSessionReplaced()
        {
            Application.Current.Dispatcher.BeginInvoke(new Action(ReturnToLoginBecauseSessionReplaced));
        }

        private void ReturnToLoginBecauseSessionReplaced()
        {
            ReturnToLogin(Strings.Dialogs_SessionReplaced);
        }

        private void HandleConnectionLost()
        {
            Application.Current.Dispatcher.BeginInvoke(new Func<Task>(HandleLossAsync));
        }

        private async Task HandleLossAsync()
        {
            Func<Task<bool>> recoverConnection = _recoverConnection;

            if (recoverConnection == null)
            {
                ReturnToLogin(GatewayErrorMessages.GetConnectionLossMessage(Situation));
            }
            else if (_recoveryGate.TryEnter())
            {
                var isRecovered = false;

                try
                {
                    isRecovered = await recoverConnection();
                }
                finally
                {
                    _recoveryGate.Release();

                    if (!isRecovered)
                    {
                        ReturnToLogin(GatewayErrorMessages.GetConnectionLossMessage(Situation));
                    }
                }
            }
        }

        private void ReturnToLogin(string message)
        {
            bool hasWindows = Application.Current.Windows.OfType<Window>().Any();

            if (hasWindows && _gate.TryEnter())
            {
                try
                {
                    CloseWindows(Application.Current.Windows.OfType<CustomDialogWindow>().ToArray());

                    Window[] openWindows = Application.Current.Windows.OfType<Window>().ToArray();
                    Window activeWindow = openWindows.FirstOrDefault(window => window.IsActive)
                        ?? openWindows.LastOrDefault();

                    CustomDialogWindow.ShowMessage(activeWindow, message);
                    _services.Windows.Create<LoginWindow>().Show();
                    ReturningToLogin?.Invoke();
                    CloseWindows(openWindows);
                }
                finally
                {
                    _gate.Release();
                }
            }
        }

        private static void CloseWindows(Window[] windows)
        {
            foreach (Window window in windows)
            {
                window.Close();
            }
        }
    }
}
