using System;
using System.Threading.Tasks;
using YachtDice.ChatServiceReference;
using YachtDice.Client.Logic.Logging;
using YachtDice.Gateway;
using YachtDice.Models;
using YachtDice.Resources;
using YachtDice.Views;

namespace YachtDice.Actions
{
    /// <summary>
    /// Joins the chat panel of a window with the connection of the player to the chat of the room. The waiting
    /// room and the match share it, so the panel only shows messages and the windows do not repeat this code.
    /// </summary>
    public sealed class ChatSession
    {
        private readonly ChatGateway _gateway;
        private readonly string _playerId;
        private ChatPanel _panel;

        /// <summary>
        /// Initializes the chat of a window.
        /// </summary>
        /// <param name="gateway">Connection of the player to the chat of the room.</param>
        /// <param name="playerId">Identifier of the player, to know which messages are their own.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public ChatSession(ChatGateway gateway, string playerId)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway), LogMessages.NullChatMessage);
            _playerId = playerId ?? throw new ArgumentNullException(nameof(playerId),
                LogMessages.NullPlayerIdMessage);
        }

        /// <summary>
        /// Shows in the panel the messages that arrived before and the new ones as they come, and sends the ones
        /// that the player writes. If the chat is not available, it tells the player and stops the writing.
        /// </summary>
        /// <param name="panel">Chat panel of the window.</param>
        /// <exception cref="ArgumentNullException">The panel is null.</exception>
        public void Attach(ChatPanel panel)
        {
            _panel = panel ?? throw new ArgumentNullException(nameof(panel), LogMessages.NullPanelMessage);

            if (_gateway.IsJoined)
            {
                _panel.MessageSubmitted += HandleMessageSubmitted;

                foreach (ChatMessage message in _gateway.Subscribe(HandleMessageReceived))
                {
                    ShowMessage(message);
                }
            }
            else
            {
                _panel.ShowNotice(Strings.Game_Chat_Unavailable);
                _panel.DisableSending();
            }
        }

        /// <summary>
        /// Stops showing the messages. The window calls it when it closes; the connection stays open for the
        /// next window.
        /// </summary>
        public void Detach()
        {
            if (_panel != null)
            {
                _panel.MessageSubmitted -= HandleMessageSubmitted;
                _gateway.Unsubscribe(HandleMessageReceived);
            }
        }

        private void HandleMessageReceived(ChatMessage message)
        {
            _panel.Dispatcher.BeginInvoke(new Action(() => ShowMessage(message)));
        }

        private void HandleMessageSubmitted(string content)
        {
            _ = SendMessageAsync(content);
        }

        private async Task SendMessageAsync(string content)
        {
            try
            {
                await _gateway.SendAsync(content);
            }
            catch (GatewayException)
            {
                _panel.ShowNotice(Strings.Game_Chat_SendFailed);
            }
        }

        private void ShowMessage(ChatMessage message)
        {
            if (message.IsInfractionNotice)
            {
                _panel.ShowNotice(string.Format(Strings.Game_Chat_InfractionNotice, message.Author));
            }
            else
            {
                _panel.AddMessage(CreateEntry(message));
            }
        }

        private ChatEntry CreateEntry(ChatMessage message)
        {
            var chatEntry = new ChatEntry
            {
                Author = message.Author,
                Content = message.Content,
                Kind = message.AuthorId == _playerId ? ChatMessageKind.Own : ChatMessageKind.Other,
                AvatarId = message.AvatarId,
                Level = message.AuthorLevel
            };

            return chatEntry;
        }
    }
}
