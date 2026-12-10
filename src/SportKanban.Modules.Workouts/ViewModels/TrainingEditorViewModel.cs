using System.Globalization;
using Prism.Commands;
using Prism.Mvvm;
using SportKanban.Core.Contracts;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Modules.Workouts.ViewModels;

/// <summary>
/// Модель представления диалогового окна создания и редактирования тренировки.
/// Выполняет разбор введённых значений, проверку данных и передаёт
/// результат обратно сервису, который открыл окно.
/// </summary>
public sealed class TrainingEditorViewModel : BindableBase
{
    private readonly ITrainingValidator _validator;
    private readonly Training _source;
    private readonly bool _isNew;

    private string _titleText = string.Empty;
    private string _description = string.Empty;
    private string _notes = string.Empty;
    private LookupItem<SportKind> _selectedSport;
    private LookupItem<TrainingIntensity> _selectedIntensity;
    private LookupItem<TrainingPriority> _selectedPriority;
    private LookupItem<TrainingStatus> _selectedStatus;
    private DateTime? _scheduledDate;
    private string _startTimeText = string.Empty;
    private string _durationText = "60";
    private string _setsText = string.Empty;
    private string _repsText = string.Empty;
    private string _weightText = string.Empty;
    private string _errorMessage = string.Empty;

    /// <summary>Создание модели представления редактора тренировки.</summary>
    public TrainingEditorViewModel(ITrainingValidator validator, Training training, bool isNew)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _source = training ?? throw new ArgumentNullException(nameof(training));
        _isNew = isNew;

        Sports = TrainingLookups.Sports;
        Intensities = TrainingLookups.Intensities;
        Priorities = TrainingLookups.Priorities;
        Statuses = TrainingLookups.Statuses;

        MapFromModel(training);

        SaveCommand = new DelegateCommand(Save);
        CancelCommand = new DelegateCommand(() => RequestClose(false));
    }

    /// <summary>Событие запроса закрытия окна: true — сохранить, false — отменить.</summary>
    public event EventHandler<bool> CloseRequested;

    /// <summary>Результат редактирования (заполняется только при сохранении).</summary>
    public Training Result { get; private set; }

    /// <summary>Заголовок окна.</summary>
    public string WindowTitle => _isNew ? "Новая тренировка" : "Редактирование тренировки";

    /// <summary>Подзаголовок окна.</summary>
    public string WindowSubtitle => _isNew
        ? "Заполните карточку тренировки и сохраните её в плане"
        : "Измените параметры тренировки и сохраните изменения";

    /// <summary>Справочник видов спорта.</summary>
    public IReadOnlyList<LookupItem<SportKind>> Sports { get; }

    /// <summary>Справочник интенсивности.</summary>
    public IReadOnlyList<LookupItem<TrainingIntensity>> Intensities { get; }

    /// <summary>Справочник приоритетов.</summary>
    public IReadOnlyList<LookupItem<TrainingPriority>> Priorities { get; }

    /// <summary>Справочник колонок доски.</summary>
    public IReadOnlyList<LookupItem<TrainingStatus>> Statuses { get; }

    /// <summary>Название тренировки.</summary>
    public string TitleText
    {
        get => _titleText;
        set => SetProperty(ref _titleText, value);
    }

    /// <summary>Описание тренировки.</summary>
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    /// <summary>Дополнительная заметка.</summary>
    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    /// <summary>Выбранный вид спорта.</summary>
    public LookupItem<SportKind> SelectedSport
    {
        get => _selectedSport;
        set
        {
            if (value == null)
            {
                return;
            }

            if (SetProperty(ref _selectedSport, value))
            {
                RaisePropertyChanged(nameof(IsStrength));
            }
        }
    }

    /// <summary>Выбранная интенсивность.</summary>
    public LookupItem<TrainingIntensity> SelectedIntensity
    {
        get => _selectedIntensity;
        set
        {
            if (value != null)
            {
                SetProperty(ref _selectedIntensity, value);
            }
        }
    }

    /// <summary>Выбранный приоритет.</summary>
    public LookupItem<TrainingPriority> SelectedPriority
    {
        get => _selectedPriority;
        set
        {
            if (value != null)
            {
                SetProperty(ref _selectedPriority, value);
            }
        }
    }

    /// <summary>Выбранная колонка доски.</summary>
    public LookupItem<TrainingStatus> SelectedStatus
    {
        get => _selectedStatus;
        set
        {
            if (value != null)
            {
                SetProperty(ref _selectedStatus, value);
            }
        }
    }

    /// <summary>Дата тренировки.</summary>
    public DateTime? ScheduledDate
    {
        get => _scheduledDate;
        set => SetProperty(ref _scheduledDate, value);
    }

    /// <summary>Время начала тренировки в виде текста.</summary>
    public string StartTimeText
    {
        get => _startTimeText;
        set => SetProperty(ref _startTimeText, value);
    }

    /// <summary>Продолжительность тренировки в минутах.</summary>
    public string DurationText
    {
        get => _durationText;
        set => SetProperty(ref _durationText, value);
    }

    /// <summary>Количество подходов.</summary>
    public string SetsText
    {
        get => _setsText;
        set => SetProperty(ref _setsText, value);
    }

    /// <summary>Количество повторений.</summary>
    public string RepsText
    {
        get => _repsText;
        set => SetProperty(ref _repsText, value);
    }

    /// <summary>Рабочий вес в килограммах.</summary>
    public string WeightText
    {
        get => _weightText;
        set => SetProperty(ref _weightText, value);
    }

    /// <summary>Текст ошибки проверки данных.</summary>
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

    /// <summary>Признак силовой тренировки: показывать поля подходов и веса.</summary>
    public bool IsStrength => SelectedSport?.Value == SportKind.Strength;

    /// <summary>Команда сохранения.</summary>
    public DelegateCommand SaveCommand { get; }

    /// <summary>Команда отмены.</summary>
    public DelegateCommand CancelCommand { get; }

    private void MapFromModel(Training training)
    {
        TitleText = training.Title ?? string.Empty;
        Description = training.Description ?? string.Empty;
        Notes = training.Notes ?? string.Empty;
        SelectedSport = Find(Sports, training.Sport);
        SelectedIntensity = Find(Intensities, training.Intensity);
        SelectedPriority = Find(Priorities, training.Priority);
        SelectedStatus = Find(Statuses, training.Status);
        ScheduledDate = training.ScheduledDate;
        StartTimeText = training.StartTime.HasValue
            ? training.StartTime.Value.ToString(@"hh\:mm")
            : string.Empty;
        DurationText = training.DurationMinutes.ToString(CultureInfo.InvariantCulture);
        SetsText = training.Sets.HasValue ? training.Sets.Value.ToString() : string.Empty;
        RepsText = training.Reps.HasValue ? training.Reps.Value.ToString() : string.Empty;
        WeightText = training.WeightKg.HasValue ? TextFormat.Number(training.WeightKg.Value) : string.Empty;
    }

    private static LookupItem<T> Find<T>(IReadOnlyList<LookupItem<T>> items, T value)
    {
        foreach (var item in items)
        {
            if (EqualityComparer<T>.Default.Equals(item.Value, value))
            {
                return item;
            }
        }

        return items[0];
    }

    private void Save()
    {
        try
        {
            if (!TryBuildTraining(out var training, out var parseError))
            {
                ErrorMessage = parseError;
                return;
            }

            var validation = _validator.Validate(training);
            if (!validation.IsValid)
            {
                ErrorMessage = validation.Message;
                return;
            }

            ErrorMessage = string.Empty;
            Result = training;
            RequestClose(true);
        }
        catch (Exception exception)
        {
            ErrorMessage = "Не удалось сохранить тренировку: " + exception.Message;
        }
    }

    private bool TryBuildTraining(out Training training, out string error)
    {
        training = null;
        error = null;

        if (!TryParseInt(DurationText, out var duration))
        {
            error = "Продолжительность тренировки должна быть целым числом минут.";
            return false;
        }

        int? sets = null;
        if (!string.IsNullOrWhiteSpace(SetsText))
        {
            if (!TryParseInt(SetsText, out var setsValue))
            {
                error = "Количество подходов должно быть целым числом.";
                return false;
            }

            sets = setsValue;
        }

        int? reps = null;
        if (!string.IsNullOrWhiteSpace(RepsText))
        {
            if (!TryParseInt(RepsText, out var repsValue))
            {
                error = "Количество повторений должно быть целым числом.";
                return false;
            }

            reps = repsValue;
        }

        double? weight = null;
        if (!string.IsNullOrWhiteSpace(WeightText))
        {
            if (!TryParseDouble(WeightText, out var weightValue))
            {
                error = "Рабочий вес должен быть числом.";
                return false;
            }

            weight = weightValue;
        }

        TimeSpan? startTime = null;
        if (!string.IsNullOrWhiteSpace(StartTimeText))
        {
            if (!TryParseTime(StartTimeText, out var timeValue))
            {
                error = "Время начала тренировки укажите в формате ЧЧ:ММ.";
                return false;
            }

            startTime = timeValue;
        }

        var result = _source.Copy();
        result.Title = (TitleText ?? string.Empty).Trim();
        result.Description = (Description ?? string.Empty).Trim();
        result.Notes = (Notes ?? string.Empty).Trim();
        result.Sport = SelectedSport.Value;
        result.Intensity = SelectedIntensity.Value;
        result.Priority = SelectedPriority.Value;
        result.Status = SelectedStatus.Value;
        result.ScheduledDate = ScheduledDate;
        result.StartTime = startTime;
        result.DurationMinutes = duration;

        if (result.Sport == SportKind.Strength)
        {
            result.Sets = sets;
            result.Reps = reps;
            result.WeightKg = weight;
        }
        else
        {
            result.Sets = null;
            result.Reps = null;
            result.WeightKg = null;
        }

        training = result;
        return true;
    }

    private static bool TryParseInt(string text, out int value) =>
        int.TryParse((text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture,
            out value);

    private static bool TryParseDouble(string text, out double value)
    {
        var normalized = (text ?? string.Empty).Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryParseTime(string text, out TimeSpan value)
    {
        var normalized = (text ?? string.Empty).Trim();
        if (TimeSpan.TryParseExact(normalized, @"hh\:mm", CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        return TimeSpan.TryParseExact(normalized, @"h\:mm", CultureInfo.InvariantCulture, out value);
    }

    private void RequestClose(bool save)
    {
        CloseRequested?.Invoke(this, save);
    }
}
