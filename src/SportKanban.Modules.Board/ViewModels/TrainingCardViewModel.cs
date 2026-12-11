using Prism.Commands;
using Prism.Mvvm;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Modules.Board.ViewModels;

/// <summary>
/// Действия, которые карточка тренировки может запросить у доски.
/// Реализуется моделью представления доски, поэтому карточка не хранит
/// ссылок на сервисы и остаётся простым элементом отображения.
/// </summary>
public interface IBoardCardActions
{
    /// <summary>Открыть редактирование тренировки.</summary>
    void Edit(TrainingCardViewModel card);

    /// <summary>Создать новую тренировку с параметрами этой карточки.</summary>
    void Repeat(TrainingCardViewModel card);

    /// <summary>Удалить тренировку.</summary>
    void Delete(TrainingCardViewModel card);

    /// <summary>Открыть подробную информацию о тренировке.</summary>
    void ShowDetails(TrainingCardViewModel card);

    /// <summary>Переместить тренировку в предыдущую колонку.</summary>
    void MoveLeft(TrainingCardViewModel card);

    /// <summary>Переместить тренировку в следующую колонку.</summary>
    void MoveRight(TrainingCardViewModel card);
}

/// <summary>
/// Модель представления карточки тренировки. Отображает данные модели
/// в подготовленном для интерфейса виде и предоставляет команды действий.
/// </summary>
public sealed class TrainingCardViewModel : BindableBase
{
    private readonly Training _model;
    private readonly IBoardCardActions _actions;

    /// <summary>Создание карточки для тренировки.</summary>
    public TrainingCardViewModel(Training model, IBoardCardActions actions)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _actions = actions ?? throw new ArgumentNullException(nameof(actions));

        EditCommand = new DelegateCommand(() => _actions.Edit(this));
        RepeatCommand = new DelegateCommand(() => _actions.Repeat(this));
        DeleteCommand = new DelegateCommand(() => _actions.Delete(this));
        DetailsCommand = new DelegateCommand(() => _actions.ShowDetails(this));
        MoveLeftCommand = new DelegateCommand(() => _actions.MoveLeft(this), () => CanMoveLeft);
        MoveRightCommand = new DelegateCommand(() => _actions.MoveRight(this), () => CanMoveRight);
    }

    /// <summary>Модель тренировки, отображаемая карточкой.</summary>
    public Training Model => _model;

    /// <summary>Идентификатор тренировки.</summary>
    public Guid Id => _model.Id;

    /// <summary>Название тренировки.</summary>
    public string Title => _model.Title;

    /// <summary>Описание тренировки.</summary>
    public string Description => _model.Description;

    /// <summary>Заметка к тренировке.</summary>
    public string NotesPreview => _model.Notes;

    /// <summary>Вид спорта (для конвертера цвета).</summary>
    public SportKind Sport => _model.Sport;

    /// <summary>Название вида спорта.</summary>
    public string SportTitle => TrainingLookups.TitleOf(_model.Sport);

    /// <summary>Значок вида спорта для карточки.</summary>
    public string SportGlyph => _model.Sport switch
    {
        SportKind.Strength => "\uD83C\uDFCB",
        SportKind.Cardio => "\uD83C\uDFC3",
        SportKind.Functional => "\uD83E\uDD38",
        SportKind.Stretching => "\uD83E\uDDD8",
        SportKind.Game => "\u26BD",
        SportKind.Swimming => "\uD83C\uDFCA",
        SportKind.MartialArts => "\uD83E\uDD4A",
        SportKind.Recovery => "\uD83D\uDECC",
        _ => "\uD83C\uDFCB"
    };

    /// <summary>Интенсивность (для конвертера цвета).</summary>
    public TrainingIntensity Intensity => _model.Intensity;

    /// <summary>Название интенсивности.</summary>
    public string IntensityTitle => TrainingLookups.TitleOf(_model.Intensity);

    /// <summary>Приоритет (для конвертера цвета).</summary>
    public TrainingPriority Priority => _model.Priority;

    /// <summary>Название приоритета.</summary>
    public string PriorityTitle => TrainingLookups.TitleOf(_model.Priority);

    /// <summary>Стадия, на которой находится тренировка.</summary>
    public TrainingStatus Status => _model.Status;

    /// <summary>Дата и время тренировки в удобном для чтения виде.</summary>
    public string DateText => TextFormat.DateWithTime(_model.ScheduledDate, _model.StartTime);

    /// <summary>Продолжительность тренировки в удобном для чтения виде.</summary>
    public string DurationText => TextFormat.Duration(_model.DurationMinutes);

    /// <summary>Параметры силовой части: подходы, повторения и рабочий вес.</summary>
    public string StrengthText
    {
        get
        {
            if (!_model.IsStrength)
            {
                return string.Empty;
            }

            var parts = new List<string>();
            if (_model.Sets.HasValue && _model.Reps.HasValue)
            {
                parts.Add($"{_model.Sets.Value} \u00D7 {_model.Reps.Value}");
            }

            if (_model.WeightKg.HasValue && _model.WeightKg.Value > 0)
            {
                parts.Add($"{_model.WeightKg.Value:0.#} кг");
            }

            return string.Join(" · ", parts);
        }
    }

    /// <summary>Признак того, что тренировка просрочена.</summary>
    public bool IsOverdue =>
        _model.Status != TrainingStatus.Completed &&
        _model.ScheduledDate.HasValue &&
        _model.ScheduledDate.Value.Date < DateTime.Today;

    /// <summary>Признак того, что тренировка выполнена.</summary>
    public bool IsCompleted => _model.Status == TrainingStatus.Completed;

    /// <summary>Признак возможности перемещения в предыдущую колонку.</summary>
    public bool CanMoveLeft => _model.Status != TrainingStatus.Backlog;

    /// <summary>Признак возможности перемещения в следующую колонку.</summary>
    public bool CanMoveRight => _model.Status != TrainingStatus.Completed;

    /// <summary>Команда открытия редактирования.</summary>
    public DelegateCommand EditCommand { get; }

    /// <summary>Команда создания тренировки по этой карточке.</summary>
    public DelegateCommand RepeatCommand { get; }

    /// <summary>Команда удаления тренировки.</summary>
    public DelegateCommand DeleteCommand { get; }

    /// <summary>Команда подробного просмотра.</summary>
    public DelegateCommand DetailsCommand { get; }

    /// <summary>Команда перемещения в предыдущую колонку.</summary>
    public DelegateCommand MoveLeftCommand { get; }

    /// <summary>Команда перемещения в следующую колонку.</summary>
    public DelegateCommand MoveRightCommand { get; }
}
