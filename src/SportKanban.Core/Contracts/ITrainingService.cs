using SportKanban.Core.Events;
using SportKanban.Core.Models;

namespace SportKanban.Core.Contracts;

/// <summary>
/// Прикладной сервис работы с тренировками: хранит набор тренировок в памяти,
/// проверяет данные, вызывает файловое хранилище и оповещает подписчиков
/// об изменениях через агрегатор событий Prism.
/// </summary>
public interface ITrainingService
{
    /// <summary>Путь к файлу, в котором хранятся данные.</summary>
    string StoragePath { get; }

    /// <summary>Дата и время последнего успешного сохранения.</summary>
    DateTime? LastSavedAt { get; }

    /// <summary>Предупреждения, полученные при загрузке данных (например, о резервной копии).</summary>
    IReadOnlyList<string> StartupWarnings { get; }

    /// <summary>Возвращает все тренировки, упорядоченные по колонкам и позиции в колонке.</summary>
    IReadOnlyList<Training> GetAll();

    /// <summary>Возвращает тренировку по идентификатору или null.</summary>
    Training GetById(Guid id);

    /// <summary>Добавляет новую тренировку и сохраняет данные.</summary>
    Training Add(Training training);

    /// <summary>Изменяет существующую тренировку и сохраняет данные.</summary>
    Training Update(Training training);

    /// <summary>Удаляет тренировку и сохраняет данные.</summary>
    void Delete(Guid id);

    /// <summary>Перемещает тренировку в другую колонку или на другую позицию текущей колонки.</summary>
    void Move(Guid id, TrainingStatus targetStatus, int targetIndex);

    /// <summary>Принудительно сохраняет текущее состояние на диск.</summary>
    void Save();

    /// <summary>
    /// Сохраняет текущий план в новый файл и продолжает работу с ним.
    /// </summary>
    void SaveAs(string storagePath);

    /// <summary>Открывает копию JSON-плана в новой базе данных. Возвращает предупреждение, если оно есть.</summary>
    string ImportJson(string sourcePath, string destinationPath);

    /// <summary>Записывает копию текущего плана в JSON.</summary>
    void ExportJson(string destinationPath);

    /// <summary>
    /// Перечитывает данные с диска. Если передан путь, хранилище переключается на новый файл.
    /// </summary>
    IReadOnlyList<string> Reload(string storagePath = null);

    /// <summary>Событие изменения набора тренировок (для подписчиков внутри приложения).</summary>
    event EventHandler<TrainingsChangedEventArgs> Changed;
}
