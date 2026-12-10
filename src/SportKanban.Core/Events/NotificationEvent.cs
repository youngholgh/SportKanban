using Prism.Events;

namespace SportKanban.Core.Events;

/// <summary>
/// Вид уведомления для пользователя.
/// </summary>
public enum NotificationKind
{
    /// <summary>Информация.</summary>
    Info,

    /// <summary>Успешное действие.</summary>
    Success,

    /// <summary>Предупреждение.</summary>
    Warning,

    /// <summary>Ошибка.</summary>
    Error
}

/// <summary>
/// Сообщение, передаваемое оболочке приложения для показа уведомления.
/// </summary>
public sealed class NotificationMessage
{
    /// <summary>Создание сообщения.</summary>
    public NotificationMessage(NotificationKind kind, string text, string title = null)
    {
        Kind = kind;
        Text = text;
        Title = title ?? DefaultTitle(kind);
        CreatedAt = DateTime.Now;
    }

    /// <summary>Вид уведомления.</summary>
    public NotificationKind Kind { get; }

    /// <summary>Текст уведомления.</summary>
    public string Text { get; }

    /// <summary>Заголовок уведомления.</summary>
    public string Title { get; }

    /// <summary>Время создания сообщения.</summary>
    public DateTime CreatedAt { get; }

    private static string DefaultTitle(NotificationKind kind) => kind switch
    {
        NotificationKind.Success => "Готово",
        NotificationKind.Warning => "Внимание",
        NotificationKind.Error => "Ошибка",
        _ => "Сообщение"
    };
}

/// <summary>
/// Событие Prism для показа уведомления в оболочке приложения.
/// </summary>
public sealed class NotificationEvent : PubSubEvent<NotificationMessage>
{
}
