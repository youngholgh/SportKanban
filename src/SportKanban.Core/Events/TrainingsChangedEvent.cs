using Prism.Events;

namespace SportKanban.Core.Events;

/// <summary>
/// Вид произошедшего изменения набора тренировок.
/// </summary>
public enum TrainingChangeKind
{
    /// <summary>Данные загружены с диска.</summary>
    Loaded,

    /// <summary>Добавлена новая тренировка.</summary>
    Added,

    /// <summary>Изменена существующая тренировка.</summary>
    Updated,

    /// <summary>Тренировка удалена.</summary>
    Deleted,

    /// <summary>Тренировка перемещена между колонками.</summary>
    Moved,

    /// <summary>Приложение переключилось на другой файл данных.</summary>
    StorageChanged
}

/// <summary>
/// Данные события изменения набора тренировок.
/// </summary>
public sealed class TrainingsChangedEventArgs : EventArgs
{
    /// <summary>Создание данных события.</summary>
    public TrainingsChangedEventArgs(TrainingChangeKind kind, Guid? trainingId = null)
    {
        Kind = kind;
        TrainingId = trainingId;
    }

    /// <summary>Вид изменения.</summary>
    public TrainingChangeKind Kind { get; }

    /// <summary>Идентификатор изменённой тренировки, если он известен.</summary>
    public Guid? TrainingId { get; }
}

/// <summary>
/// Событие Prism, публикуемое при любом изменении набора тренировок.
/// На него подписываются модели представления разных модулей
/// (доска и статистика), что обеспечивает слабую связанность.
/// </summary>
public sealed class TrainingsChangedEvent : PubSubEvent<TrainingsChangedEventArgs>
{
}
