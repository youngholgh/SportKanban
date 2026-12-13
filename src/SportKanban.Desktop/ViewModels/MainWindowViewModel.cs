using System.IO;
using System.Windows;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using Prism.Navigation.Regions;
using SportKanban.Core.Constants;
using SportKanban.Core.Contracts;
using SportKanban.Core.Events;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Desktop.ViewModels;

/// <summary>
/// Модель представления оболочки приложения: навигация между разделами,
/// команды работы с файлом данных и отображение состояния плана.
/// </summary>
public sealed class MainWindowViewModel : BindableBase
{
    private readonly IRegionManager _regionManager;
    private readonly ITrainingService _trainingService;
    private readonly IFileDialogService _fileDialogService;
    private readonly INotificationService _notificationService;
    private readonly IAppLogger _logger;

    private string _currentViewName = ViewNames.Board;
    private string _statusText = "Готово к работе";
    private string _storageInfo = string.Empty;
    private string _savedStateText = "Данные ещё не сохранялись";
    private string _planSummary = string.Empty;
    private int _totalCount;

    /// <summary>Создание модели представления оболочки.</summary>
    public MainWindowViewModel(
        IRegionManager regionManager,
        ITrainingService trainingService,
        IFileDialogService fileDialogService,
        INotificationService notificationService,
        IAppLogger logger,
        IEventAggregator eventAggregator)
    {
        _regionManager = regionManager ?? throw new ArgumentNullException(nameof(regionManager));
        _trainingService = trainingService ?? throw new ArgumentNullException(nameof(trainingService));
        _fileDialogService = fileDialogService ?? throw new ArgumentNullException(nameof(fileDialogService));
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        if (eventAggregator == null)
        {
            throw new ArgumentNullException(nameof(eventAggregator));
        }

        ShowBoardCommand = new DelegateCommand(NavigateToBoard);
        ShowStatisticsCommand = new DelegateCommand(NavigateToStatistics);
        SaveCommand = new DelegateCommand(Save);
        SaveAsCommand = new DelegateCommand(SaveAs);
        OpenCommand = new DelegateCommand(Open);

        eventAggregator
            .GetEvent<TrainingsChangedEvent>()
            .Subscribe(OnTrainingsChanged, ThreadOption.UIThread);

        RefreshStatus();
    }

    /// <summary>Заголовок приложения.</summary>
    public string ApplicationTitle => AppMessages.ApplicationTitle;

    /// <summary>Подзаголовок приложения.</summary>
    public string ApplicationSubtitle => AppMessages.ApplicationSubtitle;

    /// <summary>Имя текущего представления.</summary>
    public string CurrentViewName
    {
        get => _currentViewName;
        private set
        {
            if (SetProperty(ref _currentViewName, value))
            {
                RaisePropertyChanged(nameof(IsBoardActive));
                RaisePropertyChanged(nameof(IsStatisticsActive));
            }
        }
    }

    /// <summary>Признак открытой канбан-доски.</summary>
    public bool IsBoardActive => CurrentViewName == ViewNames.Board;

    /// <summary>Признак открытой страницы статистики.</summary>
    public bool IsStatisticsActive => CurrentViewName == ViewNames.Statistics;

    /// <summary>Текст строки состояния.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>Сведения о файле данных.</summary>
    public string StorageInfo
    {
        get => _storageInfo;
        private set => SetProperty(ref _storageInfo, value);
    }

    /// <summary>Сведения о последнем сохранении.</summary>
    public string SavedStateText
    {
        get => _savedStateText;
        private set => SetProperty(ref _savedStateText, value);
    }

    /// <summary>Сводка по плану: количество тренировок, выполнение и общая длительность.</summary>
    public string PlanSummary
    {
        get => _planSummary;
        private set => SetProperty(ref _planSummary, value);
    }

    /// <summary>Количество тренировок в плане.</summary>
    public int TotalCount
    {
        get => _totalCount;
        private set => SetProperty(ref _totalCount, value);
    }

    /// <summary>Команда открытия канбан-доски.</summary>
    public DelegateCommand ShowBoardCommand { get; }

    /// <summary>Команда открытия страницы статистики.</summary>
    public DelegateCommand ShowStatisticsCommand { get; }

    /// <summary>Команда сохранения данных в текущий файл.</summary>
    public DelegateCommand SaveCommand { get; }

    /// <summary>Команда сохранения данных в новый файл.</summary>
    public DelegateCommand SaveAsCommand { get; }

    /// <summary>Команда открытия другого файла данных.</summary>
    public DelegateCommand OpenCommand { get; }

    private void NavigateToBoard() => Navigate(ViewNames.Board);

    private void NavigateToStatistics() => Navigate(ViewNames.Statistics);

    private void Navigate(string viewName)
    {
        _regionManager.RequestNavigate(
            RegionNames.MainRegion,
            viewName,
            result =>
            {
                if (result.Success)
                {
                    CurrentViewName = viewName;
                    StatusText = viewName == ViewNames.Board
                        ? "Открыта канбан-доска тренировок"
                        : "Открыта страница статистики";
                }
                else
                {
                    _notificationService.Error("Не удалось открыть раздел.", result.Exception);
                }
            });
    }

    private void Save()
    {
        try
        {
            _trainingService.Save();
            RefreshStatus();
            StatusText = "Данные сохранены в базу";
            _notificationService.Success(AppMessages.DataSaved(TotalCount));
        }
        catch (TrainingStorageException exception)
        {
            _notificationService.Error(exception.Message, exception);
        }
        catch (Exception exception)
        {
            _logger.Error("Ошибка сохранения данных.", exception);
            _notificationService.Error(AppMessages.OperationFailed, exception);
        }
    }

    private void SaveAs()
    {
        var fileName = Path.GetFileNameWithoutExtension(_trainingService.StoragePath);
        var path = _fileDialogService.PickDataFileToSave("Сохранить план тренировок как", fileName);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            if (IsJsonPlan(path))
            {
                _trainingService.ExportJson(path);
                StatusText = "Копия плана экспортирована в JSON";
                _notificationService.Success($"План экспортирован в {path}");
                return;
            }

            _trainingService.SaveAs(path);
            RefreshStatus();
            StatusText = "План сохранён в новый файл";
            _notificationService.Success(AppMessages.StorageSwitched(_trainingService.StoragePath));
        }
        catch (TrainingStorageException exception)
        {
            _notificationService.Error(exception.Message, exception);
        }
        catch (Exception exception)
        {
            _logger.Error("Ошибка сохранения в новый файл.", exception);
            _notificationService.Error(AppMessages.OperationFailed, exception);
        }
    }

    private void Open()
    {
        var path = _fileDialogService.PickDataFileToOpen("Открыть файл плана тренировок");
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            if (IsJsonPlan(path))
            {
                ImportJson(path);
                return;
            }

            var warnings = _trainingService.Reload(path);
            RefreshStatus();
            StatusText = "Данные загружены из выбранной базы";
            _notificationService.Success(AppMessages.StorageSwitched(_trainingService.StoragePath));

            foreach (var warning in warnings)
            {
                _notificationService.Warning(warning);
            }
        }
        catch (TrainingStorageException exception)
        {
            _notificationService.Error(exception.Message, exception);
        }
        catch (Exception exception)
        {
            _logger.Error("Ошибка загрузки выбранного файла.", exception);
            _notificationService.Error(AppMessages.OperationFailed, exception);
        }
    }

    private void ImportJson(string sourcePath)
    {
        var name = Path.GetFileNameWithoutExtension(sourcePath);
        var path = _fileDialogService.PickDataFileToSave("Сохранить импортированный план в новую базу", name,
            databaseOnly: true);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var warning = _trainingService.ImportJson(sourcePath, path);
        RefreshStatus();
        StatusText = "План импортирован из JSON";
        _notificationService.Success(AppMessages.StorageSwitched(_trainingService.StoragePath));
        if (!string.IsNullOrWhiteSpace(warning))
        {
            _notificationService.Warning(warning);
        }
    }

    private static bool IsJsonPlan(string path) =>
        string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase);

    private void OnTrainingsChanged(TrainingsChangedEventArgs args) => RefreshStatus();

    private void RefreshStatus()
    {
        try
        {
            var items = _trainingService.GetAll();
            TotalCount = items.Count;
            PlanSummary = BuildPlanSummary(items);
            StorageInfo = "База данных: " + _trainingService.StoragePath;
            SavedStateText = _trainingService.LastSavedAt.HasValue
                ? "Сохранено: " + TextFormat.Timestamp(_trainingService.LastSavedAt)
                : "План загружен";
        }
        catch (Exception exception)
        {
            PlanSummary = string.Empty;
            StorageInfo = "База данных недоступна";
            SavedStateText = exception.Message;
        }
    }

    private static string BuildPlanSummary(IReadOnlyCollection<Training> items)
    {
        if (items.Count == 0)
        {
            return "План пуст";
        }

        var minutes = items.Sum(training => training.DurationMinutes);
        return $"Тренировок: {items.Count} · общее время плана: {TextFormat.Duration(minutes)}";
    }
}
