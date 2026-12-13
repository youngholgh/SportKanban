using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using SportKanban.Core.Contracts;
using SportKanban.Core.Events;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Modules.Statistics.ViewModels;

/// <summary>
/// Карточка ключевого показателя на странице аналитики.
/// </summary>
public sealed class KpiCard
{
    /// <summary>Создание карточки показателя.</summary>
    public KpiCard(string title, string value, string caption)
    {
        Title = title;
        Value = value;
        Caption = caption;
    }

    /// <summary>Название показателя.</summary>
    public string Title { get; }

    /// <summary>Значение показателя.</summary>
    public string Value { get; }

    /// <summary>Пояснение к показателю.</summary>
    public string Caption { get; }
}

/// <summary>
/// Модель представления страницы статистики. Подписывается на событие
/// изменения тренировок, поэтому показатели обновляются сразу после
/// любого изменения на канбан-доске другого модуля.
/// </summary>
public sealed class StatisticsViewModel : BindableBase
{
    private readonly ITrainingService _trainingService;
    private readonly IStatisticsService _statisticsService;
    private readonly IStatisticsCsvExporter _csvExporter;
    private readonly IFileDialogService _fileDialogService;
    private readonly INotificationService _notificationService;
    private StatisticsReport _report = StatisticsReport.Empty;
    private string _errorMessage = string.Empty;
    private DateTime? _periodStart;
    private DateTime? _periodEnd;

    /// <summary>Создание модели представления статистики.</summary>
    public StatisticsViewModel(
        ITrainingService trainingService,
        IStatisticsService statisticsService,
        IStatisticsCsvExporter csvExporter,
        IFileDialogService fileDialogService,
        INotificationService notificationService,
        IEventAggregator eventAggregator)
    {
        _trainingService = trainingService ?? throw new ArgumentNullException(nameof(trainingService));
        _statisticsService = statisticsService ?? throw new ArgumentNullException(nameof(statisticsService));
        _csvExporter = csvExporter ?? throw new ArgumentNullException(nameof(csvExporter));
        _fileDialogService = fileDialogService ?? throw new ArgumentNullException(nameof(fileDialogService));
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        if (eventAggregator == null)
        {
            throw new ArgumentNullException(nameof(eventAggregator));
        }

        RefreshCommand = new DelegateCommand(Refresh);
        ResetPeriodCommand = new DelegateCommand(ResetPeriod);
        ExportCsvCommand = new DelegateCommand(ExportCsv).ObservesCanExecute(() => CanExport);

        eventAggregator
            .GetEvent<TrainingsChangedEvent>()
            .Subscribe(OnTrainingsChanged, ThreadOption.UIThread);

        Refresh();
    }

    /// <summary>Отчёт по тренировочному плану.</summary>
    public StatisticsReport Report
    {
        get => _report;
        private set
        {
            if (SetProperty(ref _report, value))
            {
                RaisePropertyChanged(nameof(KpiCards));
                RaisePropertyChanged(nameof(HasData));
                RaisePropertyChanged(nameof(ShowEmptyState));
                RaisePropertyChanged(nameof(CanExport));
                RaisePropertyChanged(nameof(BySport));
                RaisePropertyChanged(nameof(ByIntensity));
                RaisePropertyChanged(nameof(ByStatus));
            }
        }
    }

    /// <summary>Ключевые показатели плана.</summary>
    public IReadOnlyList<KpiCard> KpiCards
    {
        get
        {
            var report = _report;
            return new[]
            {
                new KpiCard("Всего тренировок", report.TotalCount.ToString(), "записей в плане"),
                new KpiCard("Выполнено", report.CompletedCount.ToString(),
                    $"выполнение плана {report.CompletionPercent:0.#}%"),
                new KpiCard("Объём тренировок", $"{report.TotalMinutes / 60.0:0.#} ч",
                    $"средняя длительность {TextFormat.Duration((int)Math.Round(report.AverageMinutes))}"),
                new KpiCard("Силовые тренировки", report.StrengthCount.ToString(),
                    $"общий тоннаж {report.TotalTonnage:0} кг")
            };
        }
    }

    /// <summary>Признак наличия данных для отображения.</summary>
    public bool HasData => _report.TotalCount > 0;

    public bool ShowEmptyState => !HasData && !HasError;

    public bool CanExport => HasData && !HasError;

    public string EmptyStateText => Period.HasBounds
        ? "В выбранном периоде нет тренировок с плановой датой."
        : "Показатели появятся, когда в плане будет хотя бы одна тренировка.";

    public DateTime? PeriodStart
    {
        get => _periodStart;
        set
        {
            if (SetProperty(ref _periodStart, value))
            {
                Refresh();
            }
        }
    }

    public DateTime? PeriodEnd
    {
        get => _periodEnd;
        set
        {
            if (SetProperty(ref _periodEnd, value))
            {
                Refresh();
            }
        }
    }

    /// <summary>Распределение по видам спорта.</summary>
    public IReadOnlyList<SportShare> BySport => _report.BySport;

    /// <summary>Распределение по интенсивности.</summary>
    public IReadOnlyList<IntensityShare> ByIntensity => _report.ByIntensity;

    /// <summary>Распределение по колонкам доски.</summary>
    public IReadOnlyList<StatusShare> ByStatus => _report.ByStatus;

    /// <summary>Текст ошибки загрузки данных.</summary>
    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                RaisePropertyChanged(nameof(HasError));
                RaisePropertyChanged(nameof(ShowEmptyState));
                RaisePropertyChanged(nameof(CanExport));
            }
        }
    }

    /// <summary>Признак наличия ошибки.</summary>
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    /// <summary>Команда обновления показателей.</summary>
    public DelegateCommand RefreshCommand { get; }

    public DelegateCommand ResetPeriodCommand { get; }

    public DelegateCommand ExportCsvCommand { get; }

    private TrainingDateRange Period => new(ToDate(_periodStart), ToDate(_periodEnd));

    private static DateOnly? ToDate(DateTime? value) =>
        value.HasValue ? DateOnly.FromDateTime(value.Value) : null;

    private void ResetPeriod()
    {
        SetProperty(ref _periodStart, null, nameof(PeriodStart));
        SetProperty(ref _periodEnd, null, nameof(PeriodEnd));
        Refresh();
    }

    private void ExportCsv()
    {
        var report = Report;
        var period = Period;

        try
        {
            var path = _fileDialogService.PickCsvFileToSave("Сохранить статистику в CSV", "Статистика тренировок.csv");
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            _csvExporter.Save(path, report, period);
            _notificationService.Success("Статистика сохранена в CSV.");
        }
        catch (Exception exception)
        {
            _notificationService.Error("Не удалось сохранить статистику в CSV.", exception);
        }
    }

    private void Refresh()
    {
        RaisePropertyChanged(nameof(EmptyStateText));
        var period = Period;
        if (!period.IsValid)
        {
            Report = StatisticsReport.Empty;
            ErrorMessage = "Начало периода не может быть позже его окончания.";
            return;
        }

        try
        {
            var trainings = _trainingService.GetAll();
            Report = _statisticsService.Build(trainings, period);
            ErrorMessage = string.Empty;
        }
        catch (TrainingStorageException exception)
        {
            Report = StatisticsReport.Empty;
            ErrorMessage = exception.Message;
        }
        catch (Exception exception)
        {
            Report = StatisticsReport.Empty;
            ErrorMessage = AppMessages.OperationFailed + " " + exception.Message;
        }
    }

    private void OnTrainingsChanged(TrainingsChangedEventArgs args)
    {
        Refresh();
    }
}
