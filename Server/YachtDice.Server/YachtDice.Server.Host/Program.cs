using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.ServiceModel;
using System.Threading;
using System.Xml;
using Microsoft.Extensions.DependencyInjection;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Data.Repositories;
using YachtDice.Server.Host.Composition;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Services.Game;
using YachtDice.Server.Services.Players;
using YachtDice.Server.Services.Rooms;

namespace YachtDice.Server.Host
{
    /// <summary>
    /// Represents the main entry point for the WCF service host application.
    /// </summary>
    internal static class Program
    {
        private const string WarmUpEmail = "warm-up@yachtdice.local";

        private static readonly ManualResetEvent _quitEvent = new ManualResetEvent(false);

        private static void Main()
        {
            var logger = new AppLogger(typeof(Program));
            var serviceHosts = new List<ServiceHost>();
            ServiceProvider provider = null;

            Console.CancelKeyPress += HandleCancelKeyPress;
            AppDomain.CurrentDomain.UnhandledException += HandleUnhandledException;

            try
            {
                provider = new ServiceCollection().AddServerComponents().BuildServiceProvider();
                WarmUpDatabase(provider, logger);
                GameCoordinator gameCoordinator = OpenServiceHosts(provider, serviceHosts);
                logger.Info(LogMessages.StartedLogMessage);
                WaitForExit();
                gameCoordinator.KeepGamesForRestart();
                CloseServiceHosts(serviceHosts);
                logger.Info(LogMessages.StoppedLogMessage);
            }
            catch (AddressAlreadyInUseException ex)
            {
                ReportFailure(logger, ex, LogMessages.AddressInUseLogMessage);
            }
            catch (CommunicationException ex)
            {
                ReportFailure(logger, ex, LogMessages.CommunicationFailedLogMessage);
            }
            catch (Exception ex) when (IsConfigurationFailure(ex))
            {
                ReportFailure(logger, ex, LogMessages.ConfigurationFailedLogMessage);
            }
            finally
            {
                AbortServiceHosts(serviceHosts);
                provider?.Dispose();
            }
        }

        private static bool IsConfigurationFailure(Exception exception)
        {
            bool isInvalidSetting = exception is InvalidOperationException || exception is ArgumentException;
            bool isUnreadableFile = exception is IOException || exception is XmlException;
            bool isDamagedConfiguration = exception is ConfigurationErrorsException;

            return isInvalidSetting || isUnreadableFile || isDamagedConfiguration;
        }

        private static void WarmUpDatabase(IServiceProvider provider, AppLogger logger)
        {
            try
            {
                provider.GetRequiredService<IPlayerRegistrationRepository>().EmailExists(WarmUpEmail);
            }
            catch (DataAccessException ex)
            {
                logger.Error(ex, LogMessages.WarmUpFailedLogMessage);
            }
        }

        private static void HandleUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var logger = new AppLogger(typeof(Program));

            logger.Error((Exception)e.ExceptionObject, LogMessages.UnhandledErrorLogMessage);
        }

        private static void HandleCancelKeyPress(object sender, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            _quitEvent.Set();
        }

        private static GameCoordinator OpenServiceHosts(IServiceProvider provider, List<ServiceHost> serviceHosts)
        {
            GameCoordinator gameCoordinator = provider.GetRequiredService<GameCoordinator>();

            foreach (Type serviceType in ServiceRegistration.HostedServiceTypes)
            {
                serviceHosts.Add(new ServiceHost(provider.GetRequiredService(serviceType)));
            }

            provider.GetRequiredService<RoomCleaner>().Start();
            provider.GetRequiredService<UnverifiedAccountCleaner>().Start();
            gameCoordinator.RestoreSavedGames(provider.GetRequiredService<IRoomRestorer>());
            serviceHosts.ForEach(serviceHost => serviceHost.Open());

            return gameCoordinator;
        }

        private static void WaitForExit()
        {
            ThreadPool.QueueUserWorkItem(WaitForEnterKey);
            _quitEvent.WaitOne();
        }

        private static void WaitForEnterKey(object state)
        {
            Console.ReadLine();
            _quitEvent.Set();
        }

        private static void CloseServiceHosts(List<ServiceHost> serviceHosts)
        {
            foreach (ServiceHost serviceHost in serviceHosts)
            {
                if (serviceHost.State == CommunicationState.Opened)
                {
                    serviceHost.Close();
                }
            }
        }

        private static void AbortServiceHosts(List<ServiceHost> serviceHosts)
        {
            foreach (ServiceHost serviceHost in serviceHosts)
            {
                if (serviceHost.State != CommunicationState.Closed)
                {
                    serviceHost.Abort();
                }
            }
        }

        private static void ReportFailure(AppLogger logger, Exception exception, string message)
        {
            logger.Error(exception, message);
            Console.ReadLine();
        }
    }
}
