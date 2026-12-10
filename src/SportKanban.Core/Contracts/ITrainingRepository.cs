using SportKanban.Core.Models;

namespace SportKanban.Core.Contracts;

/// <summary>
/// Результат загрузки данных из файла.
/// Позволяет сервису и модели представления сообщить пользователю о том,
/// что файл отсутствовал, был повреждён или загружена резервная копия.
/// </summary>
public sealed class TrainingStorageResult
{
    /// <summary>Загруженные тренировки.</summary>
    public IReadOnlyList<Training> Trainings { get; init; } = Array.Empty<Training>();

    /// <summary>Признак того, что файл данных ещё не создавался.</summary>
    public bool FileWasMissing { get; init; }

    /// <summary>Признак того, что основной файл повреждён и данные взяты из резервной копии.</summary>
    public bool UsedBackup { get; init; }

    /// <summary>Путь, по которому сохранена повреждённая копия файла.</summary>
    public string CorruptedFileBackupPath { get; init; }

    /// <summary>Предупреждение для пользователя, если оно требуется.</summary>
    public string Warning { get; init; }
}

/// <summary>
/// Исключение файлового уровня, которое возникает при невозможности
/// прочитать или записать файл данных. Текст исключения пригоден
/// для показа пользователю.
/// </summary>
public sealed class TrainingStorageException : Exception
{
    /// <summary>Создание исключения с указанием файла и причины.</summary>
    public TrainingStorageException(string message, string filePath, Exception innerException = null)
        : base(message, innerException)
    {
        FilePath = filePath;
    }

    /// <summary>Путь к файлу, при работе с которым возникла ошибка.</summary>
    public string FilePath { get; }
}

/// <summary>
/// Файловое хранилище тренировок. Отвечает только за чтение и запись данных,
/// не содержит бизнес-логики и не зависит от интерфейса пользователя.
/// </summary>
public interface ITrainingRepository
{
    /// <summary>Путь к файлу данных. Может быть изменён при переключении файла.</summary>
    string StoragePath { get; set; }

    /// <summary>Признак существования файла данных.</summary>
    bool Exists { get; }

    /// <summary>Читает тренировки из файла, обрабатывая отсутствие и повреждение файла.</summary>
    TrainingStorageResult Load();

    /// <summary>Записывает тренировки в файл надёжным способом.</summary>
    void Save(IReadOnlyCollection<Training> trainings);
}
