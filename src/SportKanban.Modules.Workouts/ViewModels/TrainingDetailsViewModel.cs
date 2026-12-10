using Prism.Commands;
using Prism.Mvvm;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Modules.Workouts.ViewModels;

/// <summary>
/// Строка таблицы характеристик тренировки в окне подробного просмотра.
/// </summary>
public sealed class DetailRow
{
    /// <summary>Создание строки.</summary>
    public DetailRow(string label, string value)
    {
        Label = label;
        Value = value;
    }

    /// <summary>Название характеристики.</summary>
    public string Label { get; }

    /// <summary>Значение характеристики.</summary>
    public string Value { get; }
}

/// <summary>
/// Модель представления окна подробной информации о тренировке.
/// Показывает данные только для чтения и не изменяет модель.
/// </summary>
public sealed class TrainingDetailsViewModel : BindableBase
{
    private readonly Training _training;

    /// <summary>Создание модели представления для выбранной тренировки.</summary>
    public TrainingDetailsViewModel(Training training)
    {
        _training = training ?? throw new ArgumentNullException(nameof(training));
        CloseCommand = new DelegateCommand(() => CloseRequested?.Invoke(this, EventArgs.Empty));
        Rows = BuildRows(training);
    }

    /// <summary>Событие запроса закрытия окна.</summary>
    public event EventHandler CloseRequested;

    /// <summary>Название тренировки.</summary>
    public string Title => _training.Title;

    /// <summary>Название колонки, в которой находится тренировка.</summary>
    public string StatusTitle => TrainingLookups.TitleOf(_training.Status);

    /// <summary>Название вида спорта.</summary>
    public string SportTitle => TrainingLookups.TitleOf(_training.Sport);

    /// <summary>Таблица характеристик тренировки.</summary>
    public IReadOnlyList<DetailRow> Rows { get; }

    /// <summary>Описание тренировки.</summary>
    public string Description => string.IsNullOrWhiteSpace(_training.Description)
        ? "Описание не заполнено."
        : _training.Description;

    /// <summary>Заметка к тренировке.</summary>
    public string Notes => string.IsNullOrWhiteSpace(_training.Notes)
        ? "Заметок нет."
        : _training.Notes;

    /// <summary>Признак того, что тренировка выполнена.</summary>
    public bool IsCompleted => _training.Status == TrainingStatus.Completed;

    /// <summary>Команда закрытия окна.</summary>
    public DelegateCommand CloseCommand { get; }

    private static IReadOnlyList<DetailRow> BuildRows(Training training)
    {
        var rows = new List<DetailRow>
        {
            new("Вид спорта", TrainingLookups.TitleOf(training.Sport)),
            new("Колонка доски", TrainingLookups.TitleOf(training.Status)),
            new("Интенсивность", TrainingLookups.TitleOf(training.Intensity)),
            new("Приоритет", TrainingLookups.TitleOf(training.Priority)),
            new("Дата и время", TextFormat.DateWithTime(training.ScheduledDate, training.StartTime)),
            new("Продолжительность", TextFormat.Duration(training.DurationMinutes))
        };

        if (training.IsStrength)
        {
            rows.Add(new DetailRow("Подходы и повторения",
                training.Sets.HasValue && training.Reps.HasValue
                    ? $"{training.Sets.Value} × {training.Reps.Value}"
                    : "не заданы"));

            rows.Add(new DetailRow("Рабочий вес",
                training.WeightKg.HasValue
                    ? TextFormat.Number(training.WeightKg.Value) + " кг"
                    : "не задан"));
        }

        rows.Add(new DetailRow("Создана", TextFormat.Timestamp(training.CreatedAt)));
        rows.Add(new DetailRow("Изменена", TextFormat.Timestamp(training.UpdatedAt)));
        rows.Add(new DetailRow("Выполнена", TextFormat.Timestamp(training.CompletedAt)));

        return rows;
    }
}
