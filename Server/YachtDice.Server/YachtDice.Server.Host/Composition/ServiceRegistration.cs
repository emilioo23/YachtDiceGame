using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using YachtDice.Server.Contracts.Chat;
using YachtDice.Server.Contracts.Rooms;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Logic.Authentication;
using YachtDice.Server.Logic.Avatars;
using YachtDice.Server.Logic.Configuration;
using YachtDice.Server.Logic.Email;
using YachtDice.Server.Logic.Friends;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Moderation;
using YachtDice.Server.Logic.Passkeys;
using YachtDice.Server.Logic.Players;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Logic.Security;
using YachtDice.Server.Logic.TwoFactor;
using YachtDice.Server.Services.Authentication;
using YachtDice.Server.Services.Callbacks;
using YachtDice.Server.Services.Chat;
using YachtDice.Server.Services.Common;
using YachtDice.Server.Services.Friends;
using YachtDice.Server.Services.Game;
using YachtDice.Server.Services.Players;
using YachtDice.Server.Services.Presence;
using YachtDice.Server.Services.Rooms;
using YachtDice.Server.Services.TwoFactor;

namespace YachtDice.Server.Host.Composition
{
    /// <summary>
    /// Registers the components of the server in the dependency injection container. The components that keep
    /// shared state protected by locks are singletons; the ones without state are transient.
    /// </summary>
    internal static class ServiceRegistration
    {
        private const string TwoFactorSubjectResourceKey = "TwoFactor_EmailSubject";
        private const string TwoFactorBodyResourceKey = "TwoFactor_EmailBody";
        private const string PasswordResetSubjectResourceKey = "PasswordReset_EmailSubject";
        private const string PasswordResetBodyResourceKey = "PasswordReset_EmailBody";
        private const string MaxFriendsKey = "Friends.MaxFriends";
        private const string MaxPendingRequestsKey = "Friends.MaxPendingRequests";
        private const string RoomWaitingMinutesKey = "Rooms.WaitingMinutes";
        private const int SmallestAllowedNumber = 1;
        private const string OffensiveWordsPath = "Resources\\OffensiveWords.txt";
        private const string GameRulesPath = "Resources\\GameRules.xml";

        /// <summary>
        /// Gets the WCF services that the server publishes, in the order their hosts are opened.
        /// </summary>
        public static IReadOnlyList<Type> HostedServiceTypes { get; } = new[]
        {
            typeof(AuthenticationService),
            typeof(PasswordRecoveryService),
            typeof(TwoFactorManagementService),
            typeof(TwoFactorActivationService),
            typeof(AccountSecurityService),
            typeof(PasskeyManagementService),
            typeof(PasskeyLoginService),
            typeof(PlayerRegistrationService),
            typeof(PlayerService),
            typeof(StatisticsService),
            typeof(AchievementService),
            typeof(AccountService),
            typeof(RoomService),
            typeof(RoomPreparationService),
            typeof(RoomModerationService),
            typeof(RoomSearchService),
            typeof(GameService),
            typeof(ChatService),
            typeof(PresenceService),
            typeof(FriendService),
            typeof(FriendListService),
            typeof(BlockService),
            typeof(InvitationService),
            typeof(ReportService)
        };

        /// <summary>
        /// Registers every component that the WCF services of the server need.
        /// </summary>
        /// <param name="services">The collection of the container.</param>
        /// <returns>The same collection, with the components registered.</returns>
        public static IServiceCollection AddServerComponents(this IServiceCollection services)
        {
            AddRepositories(services);
            AddSharedComponents(services);
            AddAccountComponents(services);
            AddGameComponents(services);
            AddFriendComponents(services);
            AddHostedServices(services);

            return services;
        }

        private static void AddRepositories(IServiceCollection services)
        {
            services.AddTransient<IPlayerLookup, PlayerLookup>();
            services.AddTransient<IPlayerRegistrationRepository, PlayerRegistrationRepository>();
            services.AddTransient<IPlayerProfileRepository, PlayerProfileRepository>();
            services.AddTransient<IPlayerAvatarRepository, PlayerAvatarRepository>();
            services.AddTransient<IPlayerStateRepository, PlayerStateRepository>();
            services.AddTransient<IPlayerLockRepository, PlayerLockRepository>();
            services.AddTransient<IBackupCodeRepository, BackupCodeRepository>();
            services.AddTransient<IPasskeyRepository, PasskeyRepository>();
            services.AddTransient<IPasswordResetRepository, PasswordResetRepository>();
            services.AddTransient<IGameHistoryRepository, GameHistoryRepository>();
            services.AddTransient<IGameResultRepository, GameHistoryRepository>();
            services.AddTransient<IRankingRepository, RankingRepository>();
            services.AddTransient<IGameCheckpointRepository, GameCheckpointRepository>();
            services.AddTransient<IKickLogRepository, KickLogRepository>();
            services.AddTransient<IFriendRepository, FriendRepository>();
            services.AddTransient<IPlayerReportRepository, PlayerReportRepository>();
            services.AddTransient<IRoomInviteRepository, RoomInviteRepository>();
            services.AddTransient<IEmailService, EmailService>();
        }

        private static void AddSharedComponents(IServiceCollection services)
        {
            GameRules gameRules = LoadGameRules();

            services.AddSingleton<ISessionRegistry, SessionRegistry>();
            services.AddSingleton<ISessionReader>(GetSessionRegistry);
            services.AddSingleton<LoginAttemptTracker>();
            services.AddSingleton(CreateTwoFactorCodeService);
            services.AddSingleton<PasskeyChallengeStore>();
            services.AddSingleton(CreateOffensiveWordFilter());
            services.AddSingleton<IMessageCensor>(GetOffensiveWordFilter);
            services.AddSingleton(gameRules.LevelTable);
            services.AddSingleton(gameRules.TurnDuration);
            services.AddSingleton(gameRules.Achievements);
        }

        private static void AddAccountComponents(IServiceCollection services)
        {
            services.AddTransient<TwoFactorVerificationService>();
            services.AddTransient<IVerificationService, TwoFactorVerificationService>();
            services.AddTransient<IPasswordRecoveryService>(CreatePasswordService);
            services.AddTransient<AccountLockNotifier>();
            services.AddTransient(CreateLoginService);
            services.AddTransient<IPasswordChangeService>(CreatePasswordService);
            services.AddTransient<IPasskeyService, PasskeyService>();
            services.AddTransient<IPasskeyLoginService, PasskeyService>();
            services.AddTransient<ITwoFactorSettingsService, TwoFactorSettingsService>();
            services.AddTransient<ITwoFactorActivationService, TwoFactorSettingsService>();
            services.AddTransient<IRegistrationService, RegistrationService>();
            services.AddTransient<IAvatarService, AvatarService>();
            services.AddTransient<IAvatarLookup, AvatarService>();
            services.AddTransient<IPlayerStatisticsService, PlayerStatisticsService>();
            services.AddTransient<ILeaderboardService, LeaderboardService>();
            services.AddTransient<PlayerAchievements>();
            services.AddTransient<IPlayerAccountService, ProfileService>();
            services.AddTransient<IPlayerAchievementService, ProfileService>();
            services.AddTransient<IPlayerFlagService, ProfileService>();
        }

        private static void AddGameComponents(IServiceCollection services)
        {
            services.AddSingleton(CreateRoomManager);
            services.AddSingleton<IRoomOperations>(GetRoomManager);
            services.AddSingleton<IRoomQueries>(GetRoomManager);
            services.AddSingleton<IRoomChatRules>(GetRoomManager);
            services.AddSingleton<IChatRules, ChatRules>();
            services.AddSingleton<IRoomRestorer>(GetRoomManager);
            services.AddSingleton<IRoomSearch>(GetRoomManager);
            services.AddSingleton<IRoomCleanup>(GetRoomManager);
            services.AddSingleton<IRoomPreparation>(GetRoomManager);
            services.AddTransient<IKickHistoryService, KickHistoryService>();
            services.AddTransient<IDieRoller, RandomDieRoller>();
            services.AddTransient<IGameResultRecorder, GameResultRecorder>();
            services.AddSingleton<IGameManager, GameManager>();
            services.AddSingleton<GameCheckpointService>();
            services.AddSingleton<IGameCheckpointService>(GetCheckpointService);
            services.AddSingleton<IGameCheckpointReader>(GetCheckpointService);
            services.AddSingleton<GameSaver>();
            services.AddSingleton<GameCoordinator>();
            services.AddSingleton<IChannelState<IRoomCallback>, WcfChannelState<IRoomCallback>>();
            services.AddSingleton<IChannelState<IChatCallback>, WcfChannelState<IChatCallback>>();
            services.AddSingleton<RoomNotifier>();
            services.AddSingleton<RoomMembership>();
            services.AddSingleton<RoomModerator>();
            services.AddSingleton<RoomPreparer>();
            services.AddSingleton<RoomCleaner>();
        }

        private static void AddFriendComponents(IServiceCollection services)
        {
            services.AddTransient(CreateFriendshipService);
            services.AddTransient<IPlayerIdFinder>(GetFriendshipService);
            services.AddTransient<IFriendLookup>(GetFriendshipService);
            services.AddTransient<IFriendQueries>(GetFriendshipService);
            services.AddTransient<IFriendRequestService>(GetFriendshipService);
            services.AddTransient<IPlayerBlockService>(GetFriendshipService);
            services.AddTransient<IPlayerReportService, PlayerReportService>();
            services.AddTransient<IRoomInvitationService, RoomInvitationService>();
            services.AddSingleton<PresenceService>();
            services.AddSingleton<IPlayerNotifier>(GetPresenceService);
        }

        private static void AddHostedServices(IServiceCollection services)
        {
            services.AddSingleton<SessionAccess>();
            services.AddSingleton<AuthenticationService>();
            services.AddSingleton<PasswordRecoveryService>();
            services.AddSingleton<TwoFactorManagementService>();
            services.AddSingleton<TwoFactorActivationService>();
            services.AddSingleton<AccountSecurityService>();
            services.AddSingleton<PasskeyManagementService>();
            services.AddSingleton<PasskeyLoginService>();
            services.AddSingleton<PlayerRegistrationService>();
            services.AddSingleton<UnverifiedAccountCleaner>();
            services.AddSingleton<PlayerService>();
            services.AddSingleton<StatisticsService>();
            services.AddSingleton<AchievementService>();
            services.AddSingleton<AccountService>();
            services.AddSingleton<RoomService>();
            services.AddSingleton<RoomPreparationService>();
            services.AddSingleton<RoomModerationService>();
            services.AddSingleton<RoomSearchService>();
            services.AddSingleton<GameService>();
            services.AddSingleton<ChatService>();
            services.AddSingleton<FriendService>();
            services.AddSingleton<FriendListService>();
            services.AddSingleton<BlockService>();
            services.AddSingleton<InvitationService>();
            services.AddSingleton<ReportService>();
        }

        private static TwoFactorCodeService CreateTwoFactorCodeService(IServiceProvider provider)
        {
            var template = new CodeEmailTemplate(
                TwoFactorSubjectResourceKey,
                TwoFactorBodyResourceKey,
                SecureCodes.ExpirationMinutes);
            var emailSender = new CodeEmailSender(provider.GetRequiredService<IEmailService>(), template);

            return ActivatorUtilities.CreateInstance<TwoFactorCodeService>(provider, emailSender);
        }

        private static PasswordService CreatePasswordService(IServiceProvider provider)
        {
            var template = new CodeEmailTemplate(
                PasswordResetSubjectResourceKey,
                PasswordResetBodyResourceKey,
                SecureCodes.ExpirationMinutes);
            var emailSender = new CodeEmailSender(provider.GetRequiredService<IEmailService>(), template);

            return ActivatorUtilities.CreateInstance<PasswordService>(provider, emailSender);
        }

        private static ILoginService CreateLoginService(IServiceProvider provider)
        {
            LoginService loginService = ActivatorUtilities.CreateInstance<LoginService>(provider);
            AccountLockNotifier lockNotifier = provider.GetRequiredService<AccountLockNotifier>();

            loginService.AccountLockedForTheDay += (player, culture) => lockNotifier.Send(player, culture);

            return loginService;
        }

        private static ISessionRegistry GetSessionRegistry(IServiceProvider provider)
        {
            return provider.GetRequiredService<ISessionRegistry>();
        }

        private static OffensiveWordFilter GetOffensiveWordFilter(IServiceProvider provider)
        {
            return provider.GetRequiredService<OffensiveWordFilter>();
        }

        private static RoomManager CreateRoomManager(IServiceProvider provider)
        {
            RoomManager roomManager = ActivatorUtilities.CreateInstance<RoomManager>(provider);

            roomManager.WaitingMinutes = ReadPositiveNumber(RoomWaitingMinutesKey);

            return roomManager;
        }

        private static RoomManager GetRoomManager(IServiceProvider provider)
        {
            return provider.GetRequiredService<RoomManager>();
        }

        private static GameCheckpointService GetCheckpointService(IServiceProvider provider)
        {
            return provider.GetRequiredService<GameCheckpointService>();
        }

        private static FriendshipService CreateFriendshipService(IServiceProvider provider)
        {
            FriendshipService friendshipService = ActivatorUtilities.CreateInstance<FriendshipService>(provider);

            friendshipService.MaxFriends = ReadPositiveNumber(MaxFriendsKey);
            friendshipService.MaxPendingRequests = ReadPositiveNumber(MaxPendingRequestsKey);

            return friendshipService;
        }

        private static FriendshipService GetFriendshipService(IServiceProvider provider)
        {
            return provider.GetRequiredService<FriendshipService>();
        }

        private static IPlayerNotifier GetPresenceService(IServiceProvider provider)
        {
            return provider.GetRequiredService<PresenceService>();
        }

        private static int ReadPositiveNumber(string settingKey)
        {
            string configuredValue = ConfigurationManager.AppSettings[settingKey];
            bool isNumber = int.TryParse(
                configuredValue,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int configuredNumber);

            if (!isNumber || configuredNumber < SmallestAllowedNumber)
            {
                string message = string.Format(CultureInfo.InvariantCulture,
                    LogMessages.ServiceRegistrationInvalidNumberFormat, settingKey);

                throw new InvalidOperationException(message);
            }

            return configuredNumber;
        }

        private static GameRules LoadGameRules()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, GameRulesPath);

            GameRules gameRules;

            using (XmlReader reader = XmlReader.Create(path))
            {
                XDocument document = XDocument.Load(reader);

                gameRules = GameRules.Read(document);
            }

            return gameRules;
        }

        private static OffensiveWordFilter CreateOffensiveWordFilter()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, OffensiveWordsPath);

            return new OffensiveWordFilter(File.ReadAllLines(path));
        }
    }
}
