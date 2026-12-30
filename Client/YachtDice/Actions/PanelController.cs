using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using YachtDice.Client.Logic.Logging;
using YachtDice.Models;
using YachtDice.Utils;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Joins a panel with the server. The panel only shows data and tells what the player asked for; the
    /// controller asks the server and gives the answer back to the panel.
    /// </summary>
    /// <typeparam name="TPanel">Type of the panel.</typeparam>
    public abstract class PanelController<TPanel>
        where TPanel : UserControl
    {
        private readonly AppLogger _logger;

        /// <summary>
        /// Initializes the controller without a panel.
        /// </summary>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <exception cref="ArgumentNullException">The session is null.</exception>
        protected PanelController(PlayerSession session)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session), LogMessages.NullSessionMessage);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Gets the session of the player who sees the panel.
        /// </summary>
        protected PlayerSession Session { get; }

        /// <summary>
        /// Gets the panel that shows the data.
        /// </summary>
        protected TPanel Panel { get; private set; }

        /// <summary>
        /// Gets the window that has the panel.
        /// </summary>
        protected Window OwnerWindow
        {
            get { return Window.GetWindow(Panel); }
        }

        /// <summary>
        /// Starts to attend what the player asks for in the panel.
        /// </summary>
        /// <param name="panel">Panel of the window.</param>
        /// <exception cref="ArgumentNullException">The panel is null.</exception>
        public void Attach(TPanel panel)
        {
            Panel = panel ?? throw new ArgumentNullException(nameof(panel), LogMessages.NullPanelMessage);
            SubscribeToPanel();
        }

        /// <summary>
        /// Subscribes to the events of the panel.
        /// </summary>
        protected abstract void SubscribeToPanel();

        /// <summary>
        /// Runs a call to the server and tells the player if it fails.
        /// </summary>
        /// <param name="gatewayCall">Call to run.</param>
        /// <returns>A task that finishes when the call and its error handling finish.</returns>
        protected Task RunAsync(Func<Task> gatewayCall)
        {
            return GatewayCallRunner.RunAsync(OwnerWindow, _logger, gatewayCall);
        }

        /// <summary>
        /// Shows a message over the window of the panel.
        /// </summary>
        /// <param name="message">Text of the message.</param>
        protected void ShowMessage(string message)
        {
            CustomDialogWindow.ShowMessage(OwnerWindow, message);
        }

        /// <summary>
        /// Asks the player to confirm an action over the window of the panel.
        /// </summary>
        /// <param name="question">Text of the question.</param>
        /// <returns>True if the player accepts.</returns>
        protected bool Confirm(string question)
        {
            return CustomDialogWindow.Confirm(OwnerWindow, question);
        }
    }
}
