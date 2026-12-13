using System.Collections.ObjectModel;
using System.Windows.Input;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using SportKanban.Core.Contracts;
using SportKanban.Core.Events;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Modules.Board.ViewModels;

/// <summary>
/// Модель представления канбан-доски тренировок.
/// Хранит набор колонок, выполняет фильтрацию, вызывает прикладной сервис
/// и диалоговые окна, а также подписывается на событие изменения данных,
/// чтобы отражать изменения, сделанные в других частях приложения.
/// </summary>
public sealed class BoardViewModel : BindableBase, IBoardCardActions
{
    private readonly ITrainingService _trainingService;
    private readonly ITrainingEditorService _editorService;
    private readonly INotificationService _notificationService;
    private readonly IConfirmationService _confirmationService;
    private readonly List<Training> _trainings = new();

    private string _searchText = string.Empty;
    private LookupItem<SportKind?> _selectedSportFilter;
    private LookupItem<TrainingIntensity?> _selectedIntensityFilter;
    private LookupItem<TrainingPriority?> _selectedPriorityFilter;
    private int _totalCount;
    private int _visibleCount;
    private int _completedCount;
    private int _inProgressCount;

    /// <summary>Создание модели представления доски.</summary>
    public BoardViewModel(
        ITrainingService trainingService,
        ITrainingEditorService editorService,
        INotificationService notificationService,
        IConfirmationService confirmationService,
        IEventAggregator eventAggregator)
    {
        _trainingService = trainingService ?? throw new ArgumentNullException(nameof(trainingService));
        _editorService = editorService ?? throw new ArgumentNullException(nameof(editorService));
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _confirmationService = confirmationService ?? throw new ArgumentNullException(nameof(confirmationService));
        if (eventAggregator == null)
        {
            throw new ArgumentNullException(nameof(eventAggregator));
        }

        Columns = new ObservableCollection<BoardColumnViewModel>(
            TrainingLookups.StatusOrder.Select(CreateColumn));

        SportFilters = TrainingLookups.SportFilters;
        IntensityFilters = TrainingLookups.IntensityFilters;
        PriorityFilters = TrainingLookups.PriorityFilters;
        _selectedSportFilter = SportFilters[0];
        _selectedIntensityFilter = IntensityFilters[0];
        _selectedPriorityFilter = PriorityFilters[0];

        CreateTrainingCommand = new DelegateCommand(() => CreateTraining(TrainingStatus.Backlog));
        RefreshCommand = new DelegateCommand(RefreshFromStorage);
        ResetFiltersCommand = new DelegateCommand(ResetFilters);

        eventAggregator
            .GetEvent<TrainingsChangedEvent>()
            .Subscribe(OnTrainingsChanged, ThreadOption.UIThread);

        LoadTrainings();
    }

    /// <summary>Колонки канбан-доски.</summary>
    public ObservableCollection<BoardColumnViewModel> Columns { get; }

    /// <summary>Справочник фильтра по виду спорта.</summary>
    public IReadOnlyList<LookupItem<SportKind?>> SportFilters { get; }

    /// <summary>Справочник фильтра по интенсивности.</summary>
    public IReadOnlyList<LookupItem<TrainingIntensity?>> IntensityFilters { get; }

    /// <summary>Справочник фильтра по приоритету.</summary>
    public IReadOnlyList<LookupItem<TrainingPriority?>> PriorityFilters { get; }

    /// <summary>Текст поиска по названию, описанию и заметкам.</summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>Выбранный вид спорта для фильтрации.</summary>
    public LookupItem<SportKind?> SelectedSportFilter
    {
        get => _selectedSportFilter;
        set
        {
            if (SetProperty(ref _selectedSportFilter, value))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>Выбранная интенсивность для фильтрации.</summary>
    public LookupItem<TrainingIntensity?> SelectedIntensityFilter
    {
        get => _selectedIntensityFilter;
        set
        {
            if (SetProperty(ref _selectedIntensityFilter, value))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>Выбранный приоритет для фильтрации.</summary>
    public LookupItem<TrainingPriority?> SelectedPriorityFilter
    {
        get => _selectedPriorityFilter;
        set
        {
            if (SetProperty(ref _selectedPriorityFilter, value))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>Общее количество тренировок в плане.</summary>
    public int TotalCount
    {
        get => _totalCount;
        private set => SetProperty(ref _totalCount, value);
    }

    /// <summary>Количество тренировок, прошедших фильтрацию.</summary>
    public int VisibleCount
    {
        get => _visibleCount;
        private set => SetProperty(ref _visibleCount, value);
    }

    /// <summary>Количество выполненных тренировок.</summary>
    public int CompletedCount
    {
        get => _completedCount;
        private set
        {
            if (SetProperty(ref _completedCount, value))
            {
                RaisePropertyChanged(nameof(ProgressPercent));
                RaisePropertyChanged(nameof(ProgressText));
                RaisePropertyChanged(nameof(StatusSummary));
            }
        }
    }

    /// <summary>Количество тренировок в работе.</summary>
    public int InProgressCount
    {
        get => _inProgressCount;
        private set
        {
            if (SetProperty(ref _inProgressCount, value))
            {
                RaisePropertyChanged(nameof(StatusSummary));
            }
        }
    }

    /// <summary>Процент выполненных тренировок.</summary>
    public int ProgressPercent =>
        TotalCount == 0 ? 0 : (int)Math.Round(CompletedCount * 100.0 / TotalCount);

    /// <summary>Процент выполненных тренировок в виде текста.</summary>
    public string ProgressText => $"{ProgressPercent}%";

    /// <summary>Краткая сводка по плану для строки состояния доски.</summary>
    public string StatusSummary =>
        $"Всего тренировок: {TotalCount} · в работе: {InProgressCount} · выполнено: {CompletedCount}";

    /// <summary>Признак того, что в плане нет ни одной тренировки.</summary>
    public bool HasNoTrainings => TotalCount == 0;

    /// <summary>Признак того, что фильтр не дал результатов.</summary>
    public bool IsFilterEmpty => TotalCount > 0 && VisibleCount == 0;

    /// <summary>Признак включённых фильтров.</summary>
    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(SearchText) ||
        SelectedSportFilter?.Value != null ||
        SelectedIntensityFilter?.Value != null ||
        SelectedPriorityFilter?.Value != null;

    /// <summary>Команда создания тренировки в списке тренировок.</summary>
    public ICommand CreateTrainingCommand { get; }

    /// <summary>Команда повторного чтения данных с диска.</summary>
    public ICommand RefreshCommand { get; }

    /// <summary>Команда сброса фильтров.</summary>
    public ICommand ResetFiltersCommand { get; }

    /// <inheritdoc />
    public void Edit(TrainingCardViewModel card)
    {
        if (card == null)
        {
            return;
        }

        ExecuteSafely(
            () =>
            {
                var edited = _editorService.Edit(card.Model.Copy());
                if (edited == null)
                {
                    return;
                }

                _trainingService.Update(edited);
                _notificationService.Success(AppMessages.TrainingUpdated(edited.Title));
            },
            "Не удалось изменить тренировку.");
    }

    /// <inheritdoc />
    public void Repeat(TrainingCardViewModel card)
    {
        if (card != null)
        {
            SaveNewTraining(() => _editorService.CreateFrom(card.Model));
        }
    }

    /// <inheritdoc />
    public void Delete(TrainingCardViewModel card)
    {
        if (card == null)
        {
            return;
        }

        if (!_confirmationService.Confirm("Удаление тренировки", AppMessages.ConfirmDelete(card.Title)))
        {
            return;
        }

        ExecuteSafely(
            () =>
            {
                _trainingService.Delete(card.Id);
                _notificationService.Success(AppMessages.TrainingDeleted(card.Title));
            },
            "Не удалось удалить тренировку.");
    }

    /// <inheritdoc />
    public void ShowDetails(TrainingCardViewModel card)
    {
        if (card == null)
        {
            return;
        }

        ExecuteSafely(() => _editorService.ShowDetails(card.Model.Copy()),
            "Не удалось открыть информацию о тренировке.");
    }

    /// <inheritdoc />
    public void MoveLeft(TrainingCardViewModel card)
    {
        var target = GetNeighbourStatus(card, -1);
        if (target.HasValue)
        {
            MoveCard(card, target.Value);
        }
    }

    /// <inheritdoc />
    public void MoveRight(TrainingCardViewModel card)
    {
        var target = GetNeighbourStatus(card, 1);
        if (target.HasValue)
        {
            MoveCard(card, target.Value);
        }
    }

    private BoardColumnViewModel CreateColumn(TrainingStatus status) =>
        new(status, TrainingLookups.TitleOf(status), EmptyHintFor(status), CreateTraining, OnCardDropped);

    private static string EmptyHintFor(TrainingStatus status) => status switch
    {
        TrainingStatus.Backlog => "Список пуст. Нажмите «+», чтобы добавить тренировку.",
        TrainingStatus.Scheduled => "Перетащите сюда тренировку из списка.",
        TrainingStatus.Selected => "Здесь тренировки, выбранные на ближайшие дни.",
        TrainingStatus.InProgress => "Здесь тренировка, которая выполняется сейчас.",
        _ => "Выполненные тренировки появятся здесь."
    };

    private void CreateTraining(TrainingStatus status) =>
        SaveNewTraining(() => _editorService.Create(status));

    private void SaveNewTraining(Func<Training> openEditor)
    {
        ExecuteSafely(
            () =>
            {
                var created = openEditor();
                if (created == null)
                {
                    return;
                }

                _trainingService.Add(created);
                _notificationService.Success(AppMessages.TrainingAdded(created.Title));
            },
            "Не удалось создать тренировку.");
    }

    private void OnCardDropped(TrainingCardViewModel card, TrainingStatus status, int insertIndex)
    {
        if (card == null)
        {
            return;
        }

        MoveCard(card, status, insertIndex);
    }

    private void MoveCard(TrainingCardViewModel card, TrainingStatus status, int insertIndex = int.MaxValue)
    {
        if (card == null)
        {
            return;
        }

        ExecuteSafely(
            () =>
            {
                var sourceStatus = card.Status;
                // При включённом фильтре видимый порядок карточек не совпадает
                // с порядком в модели, поэтому карточка добавляется в конец колонки.
                var targetIndex = HasActiveFilters ? int.MaxValue : insertIndex;
                _trainingService.Move(card.Id, status, targetIndex);

                if (sourceStatus != status)
                {
                    _notificationService.Success(
                        AppMessages.TrainingMoved(card.Title, TrainingLookups.TitleOf(status)));
                }
            },
            "Не удалось переместить тренировку.");
    }

    private static TrainingStatus? GetNeighbourStatus(TrainingCardViewModel card, int direction)
    {
        var statuses = TrainingLookups.StatusOrder;
        var index = -1;
        for (var i = 0; i < statuses.Count; i++)
        {
            if (statuses[i] == card.Status)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return null;
        }

        var targetIndex = index + direction;
        if (targetIndex < 0 || targetIndex >= statuses.Count)
        {
            return null;
        }

        return statuses[targetIndex];
    }

    private void LoadTrainings()
    {
        try
        {
            var items = _trainingService.GetAll();
            _trainings.Clear();
            _trainings.AddRange(items);

            TotalCount = items.Count;
            CompletedCount = items.Count(training => training.Status == TrainingStatus.Completed);
            InProgressCount = items.Count(training => training.Status == TrainingStatus.InProgress);
            ApplyFilter();
        }
        catch (TrainingStorageException exception)
        {
            _notificationService.Error(exception.Message, exception);
        }
        catch (Exception exception)
        {
            _notificationService.Error(AppMessages.UnexpectedError, exception);
        }
    }

    private void ApplyFilter()
    {
        IEnumerable<Training> query = _trainings;
        var searchText = (SearchText ?? string.Empty).Trim();

        if (searchText.Length > 0)
        {
            query = query.Where(training =>
                ContainsText(training.Title, searchText) ||
                ContainsText(training.Description, searchText) ||
                ContainsText(training.Notes, searchText) ||
                ContainsText(TrainingLookups.TitleOf(training.Sport), searchText) ||
                ContainsText(TrainingLookups.TitleOf(training.Intensity), searchText));
        }

        if (SelectedSportFilter?.Value is SportKind sport)
        {
            query = query.Where(training => training.Sport == sport);
        }

        if (SelectedIntensityFilter?.Value is TrainingIntensity intensity)
        {
            query = query.Where(training => training.Intensity == intensity);
        }

        if (SelectedPriorityFilter?.Value is TrainingPriority priority)
        {
            query = query.Where(training => training.Priority == priority);
        }

        var visible = query.ToList();
        foreach (var column in Columns)
        {
            var cards = visible
                .Where(training => training.Status == column.Status)
                .OrderBy(training => training.Order)
                .Select(training => new TrainingCardViewModel(training, this));

            column.ReplaceItems(cards);
        }

        VisibleCount = visible.Count;
        RaisePropertyChanged(nameof(HasNoTrainings));
        RaisePropertyChanged(nameof(IsFilterEmpty));
        RaisePropertyChanged(nameof(HasActiveFilters));
        RaisePropertyChanged(nameof(ProgressPercent));
        RaisePropertyChanged(nameof(ProgressText));
        RaisePropertyChanged(nameof(StatusSummary));
    }

    private void RefreshFromStorage()
    {
        var warnings = _trainingService.Reload();
        LoadTrainings();

        if (warnings != null && warnings.Count > 0)
        {
            _notificationService.Warning(string.Join(Environment.NewLine, warnings));
        }
        else
        {
            _notificationService.Info("Данные перечитаны из файла.");
        }
    }

    private void ResetFilters()
    {
        _searchText = string.Empty;
        RaisePropertyChanged(nameof(SearchText));
        _selectedSportFilter = SportFilters[0];
        RaisePropertyChanged(nameof(SelectedSportFilter));
        _selectedIntensityFilter = IntensityFilters[0];
        RaisePropertyChanged(nameof(SelectedIntensityFilter));
        _selectedPriorityFilter = PriorityFilters[0];
        RaisePropertyChanged(nameof(SelectedPriorityFilter));
        ApplyFilter();
        _notificationService.Info(AppMessages.FiltersReset);
    }

    private void OnTrainingsChanged(TrainingsChangedEventArgs args)
    {
        if (args == null || args.Kind == TrainingChangeKind.Loaded)
        {
            return;
        }

        LoadTrainings();
    }

    private static bool ContainsText(string source, string searchText) =>
        !string.IsNullOrEmpty(source) &&
        source.Contains(searchText, StringComparison.OrdinalIgnoreCase);

    private void ExecuteSafely(Action action, string fallbackMessage)
    {
        try
        {
            action();
        }
        catch (TrainingValidationException exception)
        {
            _notificationService.Error(exception.Result.Message);
        }
        catch (TrainingStorageException exception)
        {
            _notificationService.Error(exception.Message, exception);
        }
        catch (InvalidOperationException exception)
        {
            _notificationService.Error(exception.Message, exception);
        }
        catch (Exception exception)
        {
            _notificationService.Error(fallbackMessage, exception);
        }
    }
}
