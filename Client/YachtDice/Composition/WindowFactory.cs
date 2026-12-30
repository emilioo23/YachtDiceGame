using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using YachtDice.Client.Logic.Logging;
using YachtDice.Models;
using YachtDice.Views;

namespace YachtDice.Composition
{
    /// <summary>
    /// Creates the windows that need a connection to the server. The container gives each window its own gateways
    /// through the constructor; whoever opens the window only gives its data, such as the session of the player.
    /// </summary>
    public sealed class WindowFactory
    {
        private readonly IServiceProvider _provider;

        /// <summary>
        /// Initializes the factory with the container of the client.
        /// </summary>
        /// <param name="provider">Container that has the gateways.</param>
        /// <exception cref="ArgumentNullException">The container is null.</exception>
        public WindowFactory(IServiceProvider provider)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider),
                LogMessages.NullDependencyMessage);
        }

        /// <summary>
        /// Creates a window that does not need data.
        /// </summary>
        /// <typeparam name="TWindow">Window to create.</typeparam>
        /// <returns>The window, not shown yet.</returns>
        public TWindow Create<TWindow>()
            where TWindow : Window
        {
            return ActivatorUtilities.CreateInstance<TWindow>(_provider);
        }

        /// <summary>
        /// Creates a window that needs one piece of data.
        /// </summary>
        /// <typeparam name="TWindow">Window to create.</typeparam>
        /// <typeparam name="TData">Type of the data.</typeparam>
        /// <param name="data">Data that the constructor of the window receives.</param>
        /// <returns>The window, not shown yet.</returns>
        public TWindow Create<TWindow, TData>(TData data)
            where TWindow : Window
        {
            return ActivatorUtilities.CreateInstance<TWindow>(_provider, data);
        }

        /// <summary>
        /// Creates a window that needs two pieces of data.
        /// </summary>
        /// <typeparam name="TWindow">Window to create.</typeparam>
        /// <typeparam name="TFirst">Type of the first piece of data.</typeparam>
        /// <typeparam name="TSecond">Type of the second piece of data.</typeparam>
        /// <param name="first">First piece of data that the constructor of the window receives.</param>
        /// <param name="second">Second piece of data that the constructor of the window receives.</param>
        /// <returns>The window, not shown yet.</returns>
        public TWindow Create<TWindow, TFirst, TSecond>(TFirst first, TSecond second)
            where TWindow : Window
        {
            return ActivatorUtilities.CreateInstance<TWindow>(_provider, first, second);
        }

        /// <summary>
        /// Creates a panel that a window shows inside.
        /// </summary>
        /// <typeparam name="TPanel">Type of the panel.</typeparam>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <returns>The panel with its dependencies.</returns>
        public TPanel CreatePanel<TPanel>(PlayerSession session)
            where TPanel : UserControl
        {
            return ActivatorUtilities.CreateInstance<TPanel>(_provider, session);
        }

        /// <summary>
        /// Creates the controller that joins a panel with the server.
        /// </summary>
        /// <typeparam name="TController">Type of the controller.</typeparam>
        /// <param name="session">Session of the player who sees the panel.</param>
        /// <returns>The controller with its dependencies, without a panel yet.</returns>
        public TController CreateController<TController>(PlayerSession session)
            where TController : class
        {
            return ActivatorUtilities.CreateInstance<TController>(_provider, session);
        }

        /// <summary>
        /// Creates the menu of a player, which is where most windows go back to.
        /// </summary>
        /// <param name="session">Session of the player.</param>
        /// <returns>The menu, not shown yet.</returns>
        public MenuWindow CreateMenu(PlayerSession session)
        {
            return Create<MenuWindow, PlayerSession>(session);
        }
    }
}
