using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using YachtDice.ChatServiceReference;
using YachtDice.Client.Logic.Chat;
using YachtDice.Gateway;
using YachtDice.Models;
using YachtDice.Resources;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Chat of a room, used in the waiting room and in the match. Once it is attached to the chat connection of
    /// the player, it shows the messages that arrive and sends the ones that the player writes. It can be hidden
    /// with a button; while it is hidden, it shows a notice with the number of messages that were not read, and
    /// a click on the notice shows the chat again.
    /// </summary>
    public partial class ChatPanel : UserControl
    {
        private const int NoUnreadMessages = 0;
        private const int EmptyLength = 0;
        private const int MessageMarginBottom = 4;
        private const int MaxMessageLength = 200;
        private const int NoLevel = 0;
        private const int AvatarSize = 20;
        private const int AvatarGap = 6;
        private const string GoodLuckMessageKey = "Game_Chat_Quick_GoodLuck";
        private const string NicePlayMessageKey = "Game_Chat_Quick_NicePlay";
        private const string SoCloseMessageKey = "Game_Chat_Quick_SoClose";
        private const string YourTurnMessageKey = "Game_Chat_Quick_YourTurn";
        private const string GoodGameMessageKey = "Game_Chat_Quick_GoodGame";
        private const string HelloMessageKey = "Lobby_Chat_Quick_Hello";
        private const string ReadyMessageKey = "Lobby_Chat_Quick_Ready";
        private const string WaitMessageKey = "Lobby_Chat_Quick_Wait";

        private static readonly string[] _quickMessageKeys =
        {
            GoodLuckMessageKey,
            NicePlayMessageKey,
            SoCloseMessageKey,
            YourTurnMessageKey,
            GoodGameMessageKey
        };

        private static readonly string[] _waitingRoomQuickMessageKeys =
        {
            HelloMessageKey,
            ReadyMessageKey,
            WaitMessageKey,
            GoodLuckMessageKey
        };

        private ChatGateway _gateway;
        private string _playerId;
        private bool _isSubscribed;
        private bool _isCollapsed;
        private int _unreadCount;

        /// <summary>
        /// Initializes the chat panel, expanded and without messages.
        /// </summary>
        public ChatPanel()
        {
            InitializeComponent();
            MessageTextBox.MaxLength = MaxMessageLength;
        }

        /// <summary>
        /// Gets or sets the height of the chat while it is shown. A parent that gives the chat a fixed place
        /// uses it to decide how much space the messages have.
        /// </summary>
        public double PanelHeight
        {
            get
            {
                return ExpandedCard.Height;
            }

            set
            {
                ExpandedCard.Height = value;
            }
        }

        /// <summary>
        /// Gets or sets whether the chat is in the waiting room, where the quick messages are about getting ready
        /// and not about the match.
        /// </summary>
        public bool IsInWaitingRoom { get; set; }

        /// <summary>
        /// Adds a message at the end of the chat. If the chat is hidden and the message was written by another
        /// player, it counts as unread and the notice shows it.
        /// </summary>
        /// <param name="author">Name of the player who wrote the message, or of the game for a notice.</param>
        /// <param name="content">Text of the message.</param>
        /// <param name="kind">Who wrote the message.</param>
        public void AddMessage(string author, string content, ChatMessageKind kind)
        {
            AddMessage(new ChatEntry
            {
                Author = author,
                Content = content,
                Kind = kind,
                AvatarId = ChatEntry.NoAvatar
            });
        }

        /// <summary>
        /// Adds a message at the end of the chat, with the avatar of its author next to the name. If the chat
        /// is hidden and the message was written by another player, it counts as unread and the notice shows it.
        /// </summary>
        /// <param name="chatEntry">Message to show.</param>
        public void AddMessage(ChatEntry chatEntry)
        {
            MessagesPanel.Children.Add(CreateMessageBlock(chatEntry));
            MessagesScrollViewer.ScrollToEnd();

            if (_isCollapsed && chatEntry.Kind == ChatMessageKind.Other)
            {
                _unreadCount++;
                ShowUnreadNotice(chatEntry.Author, chatEntry.Content);
            }
        }

        /// <summary>
        /// Connects the chat with the connection of the player. It shows the messages that arrived before and
        /// the new ones as they come. If the chat is not available, it tells the player and stops the writing.
        /// </summary>
        /// <param name="chat">Connection of the player to the chat of the room.</param>
        /// <param name="playerId">Identifier of the player, to know which messages are their own.</param>
        public void Attach(ChatGateway chat, string playerId)
        {
            _gateway = chat;
            _playerId = playerId;

            if (chat.IsJoined)
            {
                _isSubscribed = true;

                foreach (ChatMessage message in _gateway.Subscribe(HandleMessageReceived))
                {
                    ShowChatMessage(message);
                }
            }
            else
            {
                AddMessage(Strings.Game_Chat_SystemName, Strings.Game_Chat_Unavailable, ChatMessageKind.System);
                DisableSending();
            }
        }

        /// <summary>
        /// Stops showing the messages of the chat connection. The connection stays open for the next window.
        /// </summary>
        public void Detach()
        {
            if (_isSubscribed)
            {
                _isSubscribed = false;
                _gateway.Unsubscribe(HandleMessageReceived);
            }
        }

        private void DisableSending()
        {
            MessageTextBox.IsEnabled = false;
            SendButton.IsEnabled = false;
            QuickMessagesButton.IsEnabled = false;
        }

        private void ShowChatMessage(ChatMessage message)
        {
            if (message.IsInfractionNotice)
            {
                ShowInfractionNotice(message.Author);
            }
            else
            {
                ShowPlayerMessage(message);
            }
        }

        private void ShowInfractionNotice(string offenderName)
        {
            string notice = string.Format(Strings.Game_Chat_InfractionNotice, offenderName);

            AddMessage(Strings.Game_Chat_SystemName, notice, ChatMessageKind.System);
        }

        private void ShowPlayerMessage(ChatMessage message)
        {
            ChatMessageKind kind = message.AuthorId == _playerId ? ChatMessageKind.Own : ChatMessageKind.Other;

            AddMessage(new ChatEntry
            {
                Author = message.Author,
                Content = message.Content,
                Kind = kind,
                AvatarId = message.AvatarId,
                Level = message.AuthorLevel
            });
        }

        private void HandleMessageReceived(ChatMessage message)
        {
            Dispatcher.BeginInvoke(new Action(() => ShowChatMessage(message)));
        }

        private async Task SendMessageAsync(string content)
        {
            try
            {
                await _gateway.SendAsync(content);
            }
            catch (GatewayException)
            {
                AddMessage(Strings.Game_Chat_SystemName, Strings.Game_Chat_SendFailed, ChatMessageKind.System);
            }
        }

        private TextBlock CreateMessageBlock(ChatEntry chatEntry)
        {
            var textBlock = new TextBlock
            {
                Margin = new Thickness(EmptyLength, EmptyLength, EmptyLength, MessageMarginBottom),
                TextWrapping = TextWrapping.Wrap
            };

            if (chatEntry.AvatarId != ChatEntry.NoAvatar)
            {
                textBlock.Inlines.Add(CreateAvatarInline(chatEntry.AvatarId));
            }

            textBlock.Inlines.Add(new Run(FormatAuthor(chatEntry) + Strings.Game_Chat_AuthorSeparator)
            {
                FontWeight = FontWeights.Bold,
                Foreground = GetAuthorBrush(chatEntry.Kind)
            });

            textBlock.Inlines.Add(new Run(chatEntry.Content)
            {
                Foreground = GetContentBrush(chatEntry.Kind)
            });

            return textBlock;
        }

        private static string FormatAuthor(ChatEntry chatEntry)
        {
            string author = chatEntry.Author;

            if (chatEntry.Level > NoLevel)
            {
                author = string.Format(Strings.Game_Chat_AuthorLevelFormat, chatEntry.Author, chatEntry.Level);
            }

            return author;
        }

        private Brush GetAuthorBrush(ChatMessageKind kind)
        {
            string brushKey;

            if (kind == ChatMessageKind.Own)
            {
                brushKey = ThemeResourceKeys.FeltLightBrushKey;
            }
            else
            {
                brushKey = GetContentBrushKey(kind);
            }

            return (Brush)FindResource(brushKey);
        }

        private Brush GetContentBrush(ChatMessageKind kind)
        {
            return (Brush)FindResource(GetContentBrushKey(kind));
        }

        private static InlineUIContainer CreateAvatarInline(int avatarId)
        {
            var image = new Image
            {
                Source = AvatarImages.Get(avatarId),
                Width = AvatarSize,
                Height = AvatarSize,
                Margin = new Thickness(EmptyLength, EmptyLength, AvatarGap, EmptyLength)
            };

            return new InlineUIContainer(image) { BaselineAlignment = BaselineAlignment.Center };
        }

        private static string GetContentBrushKey(ChatMessageKind kind)
        {
            return kind == ChatMessageKind.System ? ThemeResourceKeys.DangerBrushKey : ThemeResourceKeys.TextBrushKey;
        }

        private void ShowUnreadNotice(string author, string content)
        {
            UnreadCountTextBlock.Text = _unreadCount.ToString();
            UnreadBadge.Visibility = Visibility.Visible;
            PreviewTextBlock.Text = author + Strings.Game_Chat_AuthorSeparator + content;
        }

        private void Expand()
        {
            _isCollapsed = false;
            _unreadCount = NoUnreadMessages;
            UnreadBadge.Visibility = Visibility.Collapsed;
            PreviewTextBlock.Text = string.Empty;
            CollapsedBar.Visibility = Visibility.Collapsed;
            ExpandedCard.Visibility = Visibility.Visible;
            MessagesScrollViewer.ScrollToEnd();
            MessageTextBox.Focus();
        }

        private void Collapse()
        {
            _isCollapsed = true;
            ExpandedCard.Visibility = Visibility.Collapsed;
            CollapsedBar.Visibility = Visibility.Visible;
        }

        private void SubmitMessage()
        {
            if (_isSubscribed)
            {
                SubmitContent(MessageTextBox.Text.Trim());
            }
        }

        private void SubmitContent(string content)
        {
            if (content.Length == EmptyLength)
            {
                MessageTextBox.Clear();
                ShowSystemNotice(Strings.Game_Chat_EmptyMessage);
            }
            else if (ChatLinkDetector.ContainsLink(content))
            {
                ShowSystemNotice(Strings.Game_Chat_LinksNotAllowed);
            }
            else
            {
                MessageTextBox.Clear();
                _ = SendMessageAsync(content);
            }
        }

        private void ShowSystemNotice(string notice)
        {
            AddMessage(Strings.Game_Chat_SystemName, notice, ChatMessageKind.System);
        }

        private void HideChatButton_Click(object sender, RoutedEventArgs e)
        {
            Collapse();
        }

        private void CollapsedBar_Click(object sender, MouseButtonEventArgs e)
        {
            Expand();
        }

        private void QuickMessagesButton_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = QuickMessagesButton };

            string[] keys = IsInWaitingRoom ? _waitingRoomQuickMessageKeys : _quickMessageKeys;

            foreach (string key in keys)
            {
                string text = Strings.ResourceManager.GetString(key, Strings.Culture);
                var item = new MenuItem { Header = text };

                item.Click += (itemSender, itemArgs) => SendQuickMessage(text);
                menu.Items.Add(item);
            }

            menu.IsOpen = true;
        }

        private void SendQuickMessage(string text)
        {
            if (_isSubscribed)
            {
                _ = SendMessageAsync(text);
            }
        }

        private void SendButton_Click(object sender, RoutedEventArgs e)
        {
            SubmitMessage();
        }

        private void MessageTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SubmitMessage();
                e.Handled = true;
            }
        }
    }
}
