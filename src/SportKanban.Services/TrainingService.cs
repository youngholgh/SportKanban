using System.IO;
using Prism.Events;
using SportKanban.Core.Contracts;
using SportKanban.Core.Events;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Services;

/// <summary>
/// Прикладной сервис тренировок. Хранит набор тренировок в памяти,
/// проверяет данные перед изменением, обеспечивает их сохранение
/// в файл и публикует событие об изменении через агрегатор событий Prism.
/// </summary>
public sealed class TrainingService : ITrainingService
{
    private readonly ITrainingRepository _repository;
    private readonly ITrainingValidator _validator;
    private readonly IEventAggregator _eventAggregator;
    private readonly IAppLogger _logger;
    private List<Training> _trainings = new();
    private readonly object _sync = new();

    private bool _initialized;

    /// <summary>Создание сервиса с внедрением зависимостей.</summary>
    public TrainingService(
        ITrainingRepository repository,
        ITrainingValidator validator,
        IEventAggregator eventAggregator,
        IAppLogger logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _eventAggregator = eventAggregator ?? throw new ArgumentNullException(nameof(eventAggregator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public string StoragePath => _repository.StoragePath;

    /// <inheritdoc />
    public DateTime? LastSavedAt { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<string> StartupWarnings { get; private set; } = Array.Empty<string>();

    /// <inheritdoc />
    public event EventHandler<TrainingsChangedEventArgs> Changed;

    /// <inheritdoc />
    public IReadOnlyList<Training> GetAll()
    {
        EnsureInitialized();
        lock (_sync)
        {
            return _trainings
                .OrderBy(training => training.Status)
                .ThenBy(training => training.Order)
                .Select(training => training.Copy())
                .ToArray();
        }
    }

    /// <inheritdoc />
    public Training GetById(Guid id)
    {
        EnsureInitialized();
        lock (_sync)
        {
            return _trainings.FirstOrDefault(training => training.Id == id)?.Copy();
        }
    }

    /// <inheritdoc />
    public Training Add(Training training)
    {
        ArgumentNullException.ThrowIfNull(training);
        EnsureInitialized();
        EnsureValid(training);

        Training stored;
        lock (_sync)
        {
            stored = training.Copy();
            if (stored.Id == Guid.Empty)
            {
                stored.Id = Guid.NewGuid();
            }

            stored.CreatedAt = DateTime.Now;
            stored.UpdatedAt = stored.CreatedAt;
            stored.Order = NextOrder(stored.Status);
            ApplyCompletionDate(stored, previousStatus: null);

            var trainings = new List<Training>(_trainings) { stored };
            PersistChanges(trainings);
        }

        RaiseChanged(TrainingChangeKind.Added, stored.Id);
        _logger.Info($"Добавлена тренировка «{stored.Title}» ({stored.Status}).");
        return stored.Copy();
    }

    /// <inheritdoc />
    public Training Update(Training training)
    {
        ArgumentNullException.ThrowIfNull(training);
        EnsureInitialized();
        EnsureValid(training);

        Training stored;
        lock (_sync)
        {
            var existing = _trainings.FirstOrDefault(item => item.Id == training.Id)
                ?? throw new InvalidOperationException(
                    "Тренировка не найдена. Возможно, она была удалена.");

            var previousStatus = existing.Status;
            var updated = training.Copy();
            updated.CreatedAt = existing.CreatedAt;
            updated.UpdatedAt = DateTime.Now;

            if (updated.Status != previousStatus)
            {
                updated.Order = NextOrder(updated.Status);
            }
            else
            {
                updated.Order = existing.Order;
            }

            ApplyCompletionDate(updated, previousStatus);
            var trainings = CopyTrainings();
            trainings[_trainings.IndexOf(existing)] = updated;
            NormalizeOrder(trainings);
            PersistChanges(trainings);
            stored = updated;
        }

        RaiseChanged(TrainingChangeKind.Updated, stored.Id);
        _logger.Info($"Изменена тренировка «{stored.Title}».");
        return stored.Copy();
    }

    /// <inheritdoc />
    public void Delete(Guid id)
    {
        EnsureInitialized();
        Training removed = null;

        lock (_sync)
        {
            removed = _trainings.FirstOrDefault(training => training.Id == id);
            if (removed == null)
            {
                return;
            }

            var trainings = CopyTrainings();
            trainings.RemoveAt(_trainings.IndexOf(removed));
            NormalizeOrder(trainings);
            PersistChanges(trainings);
        }

        RaiseChanged(TrainingChangeKind.Deleted, id);
        _logger.Info($"Удалена тренировка «{removed.Title}».");
    }

    /// <inheritdoc />
    public void Move(Guid id, TrainingStatus targetStatus, int targetIndex)
    {
        EnsureInitialized();

        lock (_sync)
        {
            var sourceIndex = _trainings.FindIndex(item => item.Id == id);
            if (sourceIndex < 0)
            {
                return;
            }

            var trainings = CopyTrainings();
            var training = trainings[sourceIndex];
            var previousStatus = training.Status;
            var targetItems = trainings
                .Where(item => item.Status == targetStatus && item.Id != id)
                .OrderBy(item => item.Order)
                .ToList();

            if (targetIndex < 0 || targetIndex > targetItems.Count)
            {
                targetIndex = targetItems.Count;
            }

            targetItems.Insert(targetIndex, training);
            training.Status = targetStatus;

            // Перенос в «Расписание» и последующие колонки требует даты:
            // если она не была задана, подставляется текущая дата.
            if (targetStatus != TrainingStatus.Backlog && training.ScheduledDate == null)
            {
                training.ScheduledDate = DateTime.Today;
            }

            ApplyCompletionDate(training, previousStatus);
            training.UpdatedAt = DateTime.Now;

            for (var index = 0; index < targetItems.Count; index++)
            {
                targetItems[index].Order = index;
            }

            NormalizeOrder(trainings);
            PersistChanges(trainings);
        }

        RaiseChanged(TrainingChangeKind.Moved, id);
    }

    /// <inheritdoc />
    public void Save()
    {
        EnsureInitialized();
        lock (_sync)
        {
            Persist(_trainings);
        }
    }

    /// <inheritdoc />
    public void SaveAs(string storagePath)
    {
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            throw new ArgumentException("Путь к файлу данных не может быть пустым.", nameof(storagePath));
        }

        EnsureInitialized();
        lock (_sync)
        {
            var previousPath = _repository.StoragePath;
            _repository.StoragePath = Path.GetFullPath(storagePath);
            try
            {
                Persist(_trainings);
            }
            catch
            {
                _repository.StoragePath = previousPath;
                throw;
            }
        }

        RaiseChanged(TrainingChangeKind.StorageChanged);
        _logger.Info($"План сохранён в новый файл: {_repository.StoragePath}.");
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Reload(string storagePath = null)
    {
        var pathChanged = false;
        var warnings = new List<string>();

        lock (_sync)
        {
            if (!string.IsNullOrWhiteSpace(storagePath))
            {
                var newPath = Path.GetFullPath(storagePath);
                pathChanged = !string.Equals(newPath, _repository.StoragePath, StringComparison.OrdinalIgnoreCase);
                _repository.StoragePath = newPath;
            }

            var result = _repository.Load();
            _trainings.Clear();
            _trainings.AddRange(result.Trainings);
            NormalizeOrder(_trainings);
            _initialized = true;

            if (result.FileWasMissing)
            {
                warnings.Add(AppMessages.FirstRunInfo);
                Persist(_trainings);
            }
            else if (result.UsedBackup)
            {
                // Данные взяты из резервной копии: восстанавливаем основной файл,
                // чтобы следующие запуски работали с корректным файлом.
                warnings.Add(result.Warning);
                Persist(_trainings);
            }
            else if (!string.IsNullOrWhiteSpace(result.Warning))
            {
                warnings.Add(result.Warning);
            }

            StartupWarnings = warnings;
        }

        RaiseChanged(pathChanged ? TrainingChangeKind.StorageChanged : TrainingChangeKind.Loaded);
        return warnings;
    }

    private void EnsureInitialized()
    {
        if (_initialized)
        {
            return;
        }

        Reload();
    }

    private void EnsureValid(Training training)
    {
        var validation = _validator.Validate(training);
        if (!validation.IsValid)
        {
            _logger.Warning($"Данные тренировки не прошли проверку: {validation.Message}");
            throw new TrainingValidationException(validation);
        }
    }

    private void ApplyCompletionDate(Training training, TrainingStatus? previousStatus)
    {
        if (training.Status == TrainingStatus.Completed)
        {
            if (previousStatus != TrainingStatus.Completed || training.CompletedAt == null)
            {
                training.CompletedAt = DateTime.Now;
            }
        }
        else
        {
            training.CompletedAt = null;
        }
    }

    private int NextOrder(TrainingStatus status) =>
        _trainings.Where(training => training.Status == status)
            .Select(training => training.Order)
            .DefaultIfEmpty(-1)
            .Max() + 1;

    private List<Training> CopyTrainings() => _trainings.Select(training => training.Copy()).ToList();

    private static void NormalizeOrder(IReadOnlyCollection<Training> trainings)
    {
        foreach (var status in TrainingLookups.StatusOrder)
        {
            var items = trainings
                .Where(training => training.Status == status)
                .OrderBy(training => training.Order)
                .ThenBy(training => training.UpdatedAt)
                .ToList();

            for (var index = 0; index < items.Count; index++)
            {
                items[index].Order = index;
            }
        }
    }

    private void PersistChanges(List<Training> trainings)
    {
        Persist(trainings);
        _trainings = trainings;
    }

    private void Persist(IReadOnlyCollection<Training> trainings)
    {
        try
        {
            _repository.Save(trainings);
            LastSavedAt = DateTime.Now;
        }
        catch (TrainingStorageException exception)
        {
            _logger.Error("Сохранение тренировок не выполнено.", exception);
            throw;
        }
    }

    private void RaiseChanged(TrainingChangeKind kind, Guid? trainingId = null)
    {
        var args = new TrainingsChangedEventArgs(kind, trainingId);
        Changed?.Invoke(this, args);
        _eventAggregator.GetEvent<TrainingsChangedEvent>().Publish(args);
    }
}
