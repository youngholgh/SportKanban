namespace SportKanban.Core.Contracts;

/// <summary>
/// Показ сообщений пользователю. Реализация передаёт сообщение в оболочку
/// приложения через агрегатор событий, поэтому сервисы и модули
/// не зависят от окон интерфейса.
/// </summary>
public interface INotificationService
{
    /// <summary>Информационное сообщение.</summary>
    void Info(string text);

    /// <summary>Сообщение об успешном действии.</summary>
    void Success(string text);

    /// <summary>Предупреждение.</summary>
    void Warning(string text);

    /// <summary>Сообщение об ошибке; исключение попадает в журнал.</summary>
    void Error(string text, Exception exception = null);
}
