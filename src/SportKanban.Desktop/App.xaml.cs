using System.Windows;
using System.Windows.Threading;
using Prism.Ioc;
using Prism.Modularity;
using Prism.Navigation.Regions;
using Prism.Unity;
using SportKanban.Core.Constants;
using SportKanban.Core.Contracts;
using SportKanban.Core.Infrastructure;
using SportKanban.Desktop.Views;
using SportKanban.Modules.Board;
using SportKanban.Modules.Statistics;
using SportKanban.Modules.Workouts;
using SportKanban.Services;
using SportKanban.Services.Storage;

namespace SportKanban.Desktop;

/// <summary>
/// Точка входа приложения на основе PrismApplication.
/// Здесь выполняется регистрация зависимостей и модулей, а также
/// настройка обработки непредвиденных исключений.
/// </summary>
public partial class App : PrismApplication
{
    /// <summary>Создание приложения и подписка на глобальные обработчики ошибок.</summary>
    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    /// <inheritdoc />
    protected override Window CreateShell() => Container.Resolve<MainWindow>();

    /// <inheritdoc />
    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        // Инфраструктурные сервисы.
        containerRegistry.RegisterSingleton<IAppLogger, FileLogger>();
        containerRegistry.RegisterSingleton<ITrainingRepository>(provider =>
            new SqliteTrainingRepository(provider.Resolve<IAppLogger>()));

        // Сервисы предметной области и вспомогательные сервисы интерфейса.
        containerRegistry.RegisterSingleton<ITrainingValidator, TrainingValidator>();
        containerRegistry.RegisterSingleton<ITrainingService, TrainingService>();
        containerRegistry.RegisterSingleton<IStatisticsService, StatisticsService>();
        containerRegistry.RegisterSingleton<IStatisticsCsvExporter, StatisticsCsvExporter>();
        containerRegistry.RegisterSingleton<INotificationService, NotificationService>();
        containerRegistry.RegisterSingleton<IFileDialogService, FileDialogService>();
        containerRegistry.RegisterSingleton<IConfirmationService, ConfirmationService>();
    }

    /// <inheritdoc />
    protected override void ConfigureModuleCatalog(IModuleCatalog moduleCatalog)
    {
        moduleCatalog.AddModule<BoardModule>();
        moduleCatalog.AddModule<TrainingModule>();
        moduleCatalog.AddModule<StatisticsModule>();
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        base.OnInitialized();

        var regionManager = Container.Resolve<IRegionManager>();
        regionManager.RegisterViewWithRegion(RegionNames.NotificationRegion, typeof(NotificationHostView));
        var notifications = Container.Resolve<INotificationService>();
        foreach (var warning in Container.Resolve<ITrainingService>().StartupWarnings)
        {
            notifications.Warning(warning);
        }

        // После инициализации всех модулей открываем канбан-доску в основной области.
        regionManager.RequestNavigate(RegionNames.MainRegion, ViewNames.Board, result =>
        {
            if (!result.Success && result.Exception != null)
            {
                Container.Resolve<IAppLogger>()
                    .Error("Не удалось открыть представление канбан-доски.", result.Exception);
            }
        });
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        HandleException(e.Exception);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        HandleException(e.ExceptionObject as Exception);
    }

    private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
    {
        HandleException(e.Exception);
        e.SetObserved();
    }

    private void HandleException(Exception exception)
    {
        if (exception == null)
        {
            return;
        }

        // Журналирование не должно мешать показу сообщения пользователю,
        // поэтому любые ошибки записи журнала подавляются.
        var logged = false;
        var logPath = AppDataPaths.LogFile;
        try
        {
            var logger = Container.Resolve<IAppLogger>();
            logPath = logger.LogFilePath;
            logger.Error(AppMessages.UnexpectedError, exception);
            logged = logger is not FileLogger fileLogger || fileLogger.IsAvailable;
        }
        catch (Exception)
        {
            logged = false;
        }

        var message = AppMessages.UnexpectedError + Environment.NewLine + Environment.NewLine + exception.Message;
        if (!logged)
        {
            // Честно сообщаем, что подробности сохранить не удалось.
            message += Environment.NewLine + Environment.NewLine + AppMessages.LogUnavailable(logPath);
        }

        MessageBox.Show(
            message,
            AppMessages.StorageErrorTitle,
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }
}
