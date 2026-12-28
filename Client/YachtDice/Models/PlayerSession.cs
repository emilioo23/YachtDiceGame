using System;
using System.Collections.Generic;
using YachtDice.Client.Logic.Logging;
using YachtDice.Composition;
using YachtDice.Gateway;

namespace YachtDice.Models
{
    /// <summary>
    /// Player who is using the application. It goes from one window to the next one through their constructors.
    /// </summary>
    public class PlayerSession
    {
        /// <summary>
        /// Initializes the session of the player.
        /// </summary>
        /// <param name="displayName">Name that identifies the player in the game.</param>
        /// <param name="firstName">First name of the player, used to greet them. It is empty for a guest.</param>
        /// <param name="services">Components that the windows share while the application is open.</param>
        public PlayerSession(string displayName, string firstName, ClientServices services)
        {
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName),
                LogMessages.NullPlayerNameMessage);
            FirstName = firstName ?? throw new ArgumentNullException(nameof(firstName),
                LogMessages.NullFirstNameMessage);
            Services = services ?? throw new ArgumentNullException(nameof(services), LogMessages.NullServicesMessage);
            Presence = new PresenceGateway();
            LastOfferedMatchCode = string.Empty;
        }

        /// <summary>
        /// Gets the name that identifies the player in the game.
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// Gets the first name of the player. It is empty for a guest.
        /// </summary>
        public string FirstName { get; }

        /// <summary>
        /// Gets or sets a value indicating whether the player entered as a guest, without an account.
        /// </summary>
        public bool IsGuest { get; set; }

        /// <summary>
        /// Gets the components that the windows share while the application is open.
        /// </summary>
        public ClientServices Services { get; }

        /// <summary>
        /// Gets or sets the secret token that the server gave when the player logged in. The gateways send it
        /// instead of the name in the operations that change the data of the player. It is empty for a guest.
        /// </summary>
        public string SessionToken { get; set; } = string.Empty;

        /// <summary>
        /// Gets the connection of the player to the presence service, shared by all the windows.
        /// </summary>
        public PresenceGateway Presence { get; }

        /// <summary>
        /// Gets or sets the code of the last match in progress that the menu offered to the player, so the
        /// offer is not repeated every time the menu opens.
        /// </summary>
        public string LastOfferedMatchCode { get; set; }

        /// <summary>
        /// Gets or sets the achievements that the player is known to have unlocked, or null before they are first read.
        /// </summary>
        public List<int> KnownAchievementIds { get; set; }

        /// <summary>
        /// Creates the session of the same player with a new username. The presence connection of this session
        /// is closed, because the server knows it by the previous name.
        /// </summary>
        /// <param name="newUsername">Username that the server already saved.</param>
        /// <returns>The session to use from now on.</returns>
        public PlayerSession Rename(string newUsername)
        {
            var renamedSession = new PlayerSession(newUsername, FirstName, Services)
            {
                IsGuest = IsGuest,
                SessionToken = SessionToken
            };

            Presence.Disconnect();

            return renamedSession;
        }
    }
}
