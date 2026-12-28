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
        /// Builds the container with the shared components, which are created once, and the gateways, which are
        /// created again for each window.
        /// </summary>
        /// <returns>The container; whoever asks for it must release it.</returns>
        public static ServiceProvider CreateProvider()
        {
            return new ServiceCollection()
                .AddSingleton<AudioSettings>()
                .AddSingleton<MusicPlayer>()
                .AddSingleton<WindowFactory>()
                .AddSingleton<ClientServices>()
                .AddTransient<AuthenticationGateway>()
                .AddTransient<PasswordRecoveryGateway>()
                .AddTransient<TwoFactorManagementGateway>()
                .AddTransient<TwoFactorActivationGateway>()
                .AddTransient<AccountSecurityGateway>()
                .AddTransient<PasskeyManagementGateway>()
                .AddTransient<PasskeyLoginGateway>()
                .AddTransient<RegistrationGateway>()
                .AddTransient<PlayerGateway>()
                .AddTransient<StatisticsGateway>()
                .AddTransient<AchievementGateway>()
                .AddTransient<AccountGateway>()
                .AddTransient<FriendGateway>()
                .AddTransient<FriendListGateway>()
                .AddTransient<BlockGateway>()
                .AddTransient<InvitationGateway>()
                .AddTransient<ReportGateway>()
                .AddTransient<FriendInviter>()
                .AddTransient<RoomListGateway>()
                .AddTransient<RoomPreparationGateway>()
                .AddTransient<RoomModerationGateway>()
                .AddTransient<RoomActions>()
                .AddTransient<PlayerLogin>()
                .AddTransient<PlayerOverview>()
                .AddTransient<ProfileEditor>()
                .BuildServiceProvider();
        }
    }
}
