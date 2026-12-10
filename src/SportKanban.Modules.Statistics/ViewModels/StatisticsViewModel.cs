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
    private StatisticsReport _report = StatisticsReport.Empty;
    private string _errorMessage = string.Empty;

    /// <summary>Создание модели представления статистики.</summary>
    public StatisticsViewModel(
        ITrainingService trainingService,
        IStatisticsService statisticsService,
        IEventAggregator eventAggregator)
    {
        _trainingService = trainingService ?? throw new ArgumentNullException(nameof(trainingService));
        _statisticsService = statisticsService ?? throw new ArgumentNullException(nameof(statisticsService));
        if (eventAggregator == null)
        {
            throw new ArgumentNullException(nameof(eventAggregator));
        }

        RefreshCommand = new DelegateCommand(Refresh);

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
            }
        }
    }

    /// <summary>Признак наличия ошибки.</summary>
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    /// <summary>Команда обновления показателей.</summary>
    public DelegateCommand RefreshCommand { get; }

    private void Refresh()
    {
        try
        {
            var trainings = _trainingService.GetAll();
            Report = _statisticsService.Build(trainings);
            ErrorMessage = string.Empty;
            RaisePropertyChanged(nameof(BySport));
            RaisePropertyChanged(nameof(ByIntensity));
            RaisePropertyChanged(nameof(ByStatus));
        }
        catch (TrainingStorageException exception)
        {
            ErrorMessage = exception.Message;
        }
        catch (Exception exception)
        {
            ErrorMessage = AppMessages.OperationFailed + " " + exception.Message;
        }
    }

    private void OnTrainingsChanged(TrainingsChangedEventArgs args)
    {
        Refresh();
    }
}
