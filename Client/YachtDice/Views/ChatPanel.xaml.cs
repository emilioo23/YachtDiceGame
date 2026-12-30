using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using YachtDice.Actions;
using YachtDice.Client.Logic.Chat;
using YachtDice.Drawings;
using YachtDice.Models;
using YachtDice.Resources;

namespace YachtDice.Views
{
    /// <summary>
    /// Chat of a room, used in the waiting room and in the match. It only shows messages and tells with an event
    /// what the player writes; <see cref="ChatSession"/> joins it with the connection to the chat. It can be
    /// hidden with a button; while it is hidden, it shows a notice with the number of messages that were not
    /// read, and a click on the notice shows the chat again.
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
        /// Occurs when the player writes a valid message or chooses a quick one. It gives the text to send.
        /// </summary>
        public event Action<string> MessageSubmitted;

        /// <summary>
        /// Gets or sets the height of the chat while it is shown. A parent that gives the chat a fixed place
        /// uses it to decide how much space the messages have.
        /// </summary>
        public double PanelHeight
        {
            get
            {
                return ExpandedChatBorder.Height;
            }

            set
            {
                ExpandedChatBorder.Height = value;
            }
        }

        /// <summary>
        /// Gets or sets whether the chat is in the waiting room, where the quick messages are about getting ready
        /// and not about the match.
        /// </summary>
        public bool IsInWaitingRoom { get; set; }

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
        /// Adds a notice of the game at the end of the chat, such as the start of the match.
        /// </summary>
        /// <param name="notice">Text of the notice.</param>
        public void ShowNotice(string notice)
        {
            AddMessage(new ChatEntry
            {
                Author = Strings.Game_Chat_SystemName,
                Content = notice,
                Kind = ChatMessageKind.System,
                AvatarId = ChatEntry.NoAvatar
            });
        }

        /// <summary>
        /// Stops the writing of messages, when the chat is not available.
        /// </summary>
        public void DisableSending()
        {
            MessageTextBox.IsEnabled = false;
            SendButton.IsEnabled = false;
            QuickMessagesButton.IsEnabled = false;
        }

        private TextBlock CreateMessageBlock(ChatEntry chatEntry)
        {
            var messageTextBlock = new TextBlock
            {
                Margin = new Thickness(EmptyLength, EmptyLength, EmptyLength, MessageMarginBottom),
                TextWrapping = TextWrapping.Wrap
            };

            if (chatEntry.AvatarId != ChatEntry.NoAvatar)
            {
                messageTextBlock.Inlines.Add(CreateAvatarInline(chatEntry.AvatarId));
            }

            messageTextBlock.Inlines.Add(new Run(FormatAuthor(chatEntry) + Strings.Game_Chat_AuthorSeparator)
            {
                FontWeight = FontWeights.Bold,
                Foreground = GetAuthorBrush(chatEntry.Kind)
            });

            messageTextBlock.Inlines.Add(new Run(chatEntry.Content)
            {
                Foreground = GetContentBrush(chatEntry.Kind)
            });

            return messageTextBlock;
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
            var avatarImage = new Image
            {
                Source = AvatarImages.Get(avatarId),
                Width = AvatarSize,
                Height = AvatarSize,
                Margin = new Thickness(EmptyLength, EmptyLength, AvatarGap, EmptyLength)
            };

            var avatarContainer = new InlineUIContainer(avatarImage) { BaselineAlignment = BaselineAlignment.Center };

            return avatarContainer;
        }

        private static string GetContentBrushKey(ChatMessageKind kind)
        {
            return kind == ChatMessageKind.System ? ThemeResourceKeys.DangerBrushKey : ThemeResourceKeys.TextBrushKey;
        }

        private void ShowUnreadNotice(string author, string content)
        {
            UnreadCountTextBlock.Text = _unreadCount.ToString();
            UnreadMessagesBorder.Visibility = Visibility.Visible;
            PreviewTextBlock.Text = author + Strings.Game_Chat_AuthorSeparator + content;
        }

        private void Expand()
        {
            _isCollapsed = false;
            _unreadCount = NoUnreadMessages;
            UnreadMessagesBorder.Visibility = Visibility.Collapsed;
            PreviewTextBlock.Text = string.Empty;
            CollapsedChatBorder.Visibility = Visibility.Collapsed;
            ExpandedChatBorder.Visibility = Visibility.Visible;
            MessagesScrollViewer.ScrollToEnd();
            MessageTextBox.Focus();
        }

        private void Collapse()
        {
            _isCollapsed = true;
            ExpandedChatBorder.Visibility = Visibility.Collapsed;
            CollapsedChatBorder.Visibility = Visibility.Visible;
        }

        private void SubmitMessage()
        {
            SubmitContent(MessageTextBox.Text.Trim());
        }

        private void SubmitContent(string content)
        {
            if (content.Length == EmptyLength)
            {
                MessageTextBox.Clear();
                ShowNotice(Strings.Game_Chat_EmptyMessage);
            }
            else if (ChatLinkDetector.ContainsLink(content))
            {
                ShowNotice(Strings.Game_Chat_LinksNotAllowed);
            }
            else
            {
                MessageTextBox.Clear();
                MessageSubmitted?.Invoke(content);
            }
        }

        private void HideChatButton_Click(object sender, RoutedEventArgs e)
        {
            Collapse();
        }

        private void CollapsedChatBorder_Click(object sender, MouseButtonEventArgs e)
        {
            Expand();
        }

        private void QuickMessagesButton_Click(object sender, RoutedEventArgs e)
        {
            var messagesContextMenu = new ContextMenu { PlacementTarget = QuickMessagesButton };

            string[] messageKeys = IsInWaitingRoom ? _waitingRoomQuickMessageKeys : _quickMessageKeys;

            foreach (string messageKey in messageKeys)
            {
                string quickMessage = Strings.ResourceManager.GetString(messageKey, Strings.Culture);
                var messageMenuItem = new MenuItem { Header = quickMessage };

                messageMenuItem.Click += (itemSender, itemArgs) => MessageSubmitted?.Invoke(quickMessage);
                messagesContextMenu.Items.Add(messageMenuItem);
            }

            messagesContextMenu.IsOpen = true;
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
