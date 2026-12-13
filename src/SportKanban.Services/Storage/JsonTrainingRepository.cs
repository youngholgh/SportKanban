using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Encodings.Web;
using SportKanban.Core.Contracts;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Services.Storage;

/// <summary>
/// Структура JSON-файла с данными приложения.
/// </summary>
public sealed class TrainingFileModel
{
    /// <summary>Версия формата файла.</summary>
    public int Version { get; set; } = 1;

    /// <summary>Дата и время последнего сохранения.</summary>
    public DateTime SavedAt { get; set; }

    /// <summary>Список тренировок.</summary>
    public List<Training> Trainings { get; set; } = new();
}

/// <summary>
/// Файловое хранилище тренировок в формате JSON.
/// Реализует надёжную запись через временный файл и резервную копию,
/// а также корректно обрабатывает отсутствующий и повреждённый файл.
/// </summary>
public sealed class JsonTrainingRepository : ITrainingRepository
{
    /// <summary>Расширение резервной копии файла данных.</summary>
    public const string BackupExtension = ".bak";

    private const string CorruptedFilePrefix = ".corrupt-";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IAppLogger _logger;

    /// <summary>Создание хранилища с путём по умолчанию.</summary>
    public JsonTrainingRepository(IAppLogger logger)
        : this(logger, AppDataPaths.TrainingsFile)
    {
    }

    /// <summary>Создание хранилища с явно указанным путём к файлу.</summary>
    public JsonTrainingRepository(IAppLogger logger, string storagePath)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            throw new ArgumentException("Путь к файлу данных не может быть пустым.", nameof(storagePath));
        }

        StoragePath = Path.GetFullPath(storagePath);
    }

    /// <inheritdoc />
    public string StoragePath { get; set; }

    /// <inheritdoc />
    public bool Exists => File.Exists(StoragePath);

    /// <summary>Путь к резервной копии файла данных.</summary>
    public string BackupPath => StoragePath + BackupExtension;

    /// <inheritdoc />
    public TrainingStorageResult Load()
    {
        if (!Exists)
        {
            _logger.Info($"Файл данных не найден: {StoragePath}. Будет создан новый план.");
            return new TrainingStorageResult { FileWasMissing = true };
        }

        try
        {
            return ReadFile(StoragePath);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or FormatException)
        {
            _logger.Error($"Файл данных повреждён: {StoragePath}", exception);
            return RecoverFromCorruptedFile(exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _logger.Error($"Не удалось прочитать файл данных: {StoragePath}", exception);
            throw new TrainingStorageException(AppMessages.LoadFailed(StoragePath), StoragePath, exception);
        }
    }

    /// <inheritdoc />
    public void Save(IReadOnlyCollection<Training> trainings)
    {
        ArgumentNullException.ThrowIfNull(trainings);

        var model = new TrainingFileModel
        {
            Version = 1,
            SavedAt = DateTime.Now,
            Trainings = trainings.Select(training => training.Copy()).ToList()
        };

        var json = JsonSerializer.Serialize(model, SerializerOptions);
        var temporaryPath = StoragePath + ".tmp";

        try
        {
            var directory = Path.GetDirectoryName(StoragePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));

            if (File.Exists(StoragePath))
            {
                File.Replace(temporaryPath, StoragePath, BackupPath, true);
            }
            else
            {
                File.Move(temporaryPath, StoragePath);
            }

            _logger.Info($"Данные сохранены: {StoragePath}, записей: {model.Trainings.Count}.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            TryDeleteFile(temporaryPath);
            _logger.Error($"Не удалось сохранить данные в файл: {StoragePath}", exception);
            throw new TrainingStorageException(AppMessages.SaveFailed(StoragePath), StoragePath, exception);
        }
    }

    /// <summary>Читает старый план и его резервную копию без изменения исходных файлов.</summary>
    public TrainingStorageResult LoadForImport(bool allowMissingMainFile = false)
    {
        try
        {
            return ReadFile(StoragePath);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or FormatException ||
                                          allowMissingMainFile && exception is FileNotFoundException)
        {
            var backup = TryLoadBackup();
            if (backup != null)
            {
                return new TrainingStorageResult
                {
                    Trainings = backup,
                    UsedBackup = true,
                    Warning = AppMessages.BackupRestored(BackupPath)
                };
            }

            throw new TrainingStorageException(AppMessages.LoadFailed(StoragePath), StoragePath, exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new TrainingStorageException(AppMessages.LoadFailed(StoragePath), StoragePath, exception);
        }
    }

    private TrainingStorageResult ReadFile(string path)
    {
        var json = File.ReadAllText(path, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(json))
        {
            _logger.Warning($"Файл данных пуст: {path}.");
            return new TrainingStorageResult();
        }

        var model = JsonSerializer.Deserialize<TrainingFileModel>(json, SerializerOptions)
                    ?? throw new InvalidDataException("Файл данных не содержит объекта JSON.");

        var trainings = Sanitize(model.Trainings);
        _logger.Info($"Загружено тренировок: {trainings.Count} из файла {path}.");
        return new TrainingStorageResult { Trainings = trainings };
    }

    private TrainingStorageResult RecoverFromCorruptedFile(Exception exception)
    {
        var corruptedCopyPath = MoveToCorruptedCopy();
        var backupResult = TryLoadBackup();

        if (backupResult != null)
        {
            return new TrainingStorageResult
            {
                Trainings = backupResult,
                UsedBackup = true,
                CorruptedFileBackupPath = corruptedCopyPath,
                Warning = AppMessages.BackupRestored(BackupPath)
            };
        }

        return new TrainingStorageResult
        {
            CorruptedFileBackupPath = corruptedCopyPath,
            Warning = AppMessages.CorruptedFileBackup(corruptedCopyPath)
        };
    }

    private string MoveToCorruptedCopy()
    {
        var corruptPath = StoragePath + CorruptedFilePrefix +
                          DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json";
        try
        {
            File.Move(StoragePath, corruptPath, true);
            _logger.Info($"Повреждённый файл сохранён как {corruptPath}.");
            return corruptPath;
        }
        catch (Exception exception)
        {
            _logger.Error("Не удалось сохранить копию повреждённого файла.", exception);
            return string.Empty;
        }
    }

    private IReadOnlyList<Training> TryLoadBackup()
    {
        if (!File.Exists(BackupPath))
        {
            return null;
        }

        try
        {
            return ReadFile(BackupPath).Trainings;
        }
        catch (Exception exception)
        {
            _logger.Error($"Не удалось прочитать резервную копию {BackupPath}.", exception);
            return null;
        }
    }

    private static IReadOnlyList<Training> Sanitize(IEnumerable<Training> trainings)
    {
        if (trainings == null)
        {
            return Array.Empty<Training>();
        }

        var identifiers = new HashSet<Guid>();
        var result = new List<Training>();

        foreach (var training in trainings)
        {
            if (training == null || string.IsNullOrWhiteSpace(training.Title))
            {
                continue;
            }

            if (training.Id == Guid.Empty || !identifiers.Add(training.Id))
            {
                training.Id = Guid.NewGuid();
                identifiers.Add(training.Id);
            }

            if (!Enum.IsDefined(training.Sport))
            {
                training.Sport = SportKind.Strength;
            }

            if (!Enum.IsDefined(training.Intensity))
            {
                training.Intensity = TrainingIntensity.Medium;
            }

            if (!Enum.IsDefined(training.Priority))
            {
                training.Priority = TrainingPriority.Medium;
            }

            if (!Enum.IsDefined(training.Status))
            {
                training.Status = TrainingStatus.Backlog;
            }

            training.DurationMinutes = Math.Clamp(training.DurationMinutes, 1, 600);
            training.Order = Math.Max(0, training.Order);
            result.Add(training);
        }

        return result;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Удаление временного файла не является критичным для работы приложения.
        }
    }
}
