using Microsoft.Extensions.DependencyInjection;
using YachtDice.Actions;
using YachtDice.Audio;
using YachtDice.Client.Logic.Audio;
using YachtDice.Gateway;

namespace YachtDice.Composition
{
    /// <summary>
    /// Registers the components of the client in the container.
    /// </summary>
    public static class ClientRegistration
    {
        /// <summary>
        /// Builds the container with the shared components, which are created once, and the ones of the windows,
        /// which are created again for each window.
        /// </summary>
        /// <returns>The container; whoever asks for it must release it.</returns>
        public static ServiceProvider CreateProvider()
        {
            var services = new ServiceCollection();

            AddSharedComponents(services);
            AddWindowComponents(services);

            return services.BuildServiceProvider();
        }

        private static void AddSharedComponents(IServiceCollection services)
        {
            services.AddSingleton<AudioSettings>();
            services.AddSingleton<MusicPlayer>();
            services.AddSingleton<WindowFactory>();
            services.AddSingleton<ClientServices>();
        }

        private static void AddWindowComponents(IServiceCollection services)
        {
            services.AddTransient<AuthenticationGateway>();
            services.AddTransient<PasswordRecoveryGateway>();
            services.AddTransient<TwoFactorManagementGateway>();
            services.AddTransient<TwoFactorActivationGateway>();
            services.AddTransient<AccountSecurityGateway>();
            services.AddTransient<PasskeyManagementGateway>();
            services.AddTransient<PasskeyLoginGateway>();
            services.AddTransient<RegistrationGateway>();
            services.AddTransient<PlayerGateway>();
            services.AddTransient<StatisticsGateway>();
            services.AddTransient<AchievementGateway>();
            services.AddTransient<AccountGateway>();
            services.AddTransient<FriendGateway>();
            services.AddTransient<FriendListGateway>();
            services.AddTransient<BlockGateway>();
            services.AddTransient<InvitationGateway>();
            services.AddTransient<ReportGateway>();
            services.AddTransient<RoomListGateway>();
            services.AddTransient<RoomPreparationGateway>();
            services.AddTransient<RoomModerationGateway>();
            services.AddTransient<FriendInviter>();
            services.AddTransient<RoomActions>();
            services.AddTransient<PlayerLogin>();
            services.AddTransient<PlayerOverview>();
            services.AddTransient<ProfileEditor>();
        }
    }
}
