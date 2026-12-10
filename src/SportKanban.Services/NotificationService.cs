using Prism.Events;
using SportKanban.Core.Contracts;
using SportKanban.Core.Events;

namespace SportKanban.Services;

/// <summary>
/// Сервис уведомлений. Не работает с окнами напрямую: сообщение публикуется
/// через агрегатор событий Prism, а показывает его оболочка приложения.
/// </summary>
public sealed class NotificationService : INotificationService
{
    private readonly IEventAggregator _eventAggregator;
    private readonly IAppLogger _logger;

    /// <summary>Создание сервиса уведомлений.</summary>
    public NotificationService(IEventAggregator eventAggregator, IAppLogger logger)
    {
        _eventAggregator = eventAggregator ?? throw new ArgumentNullException(nameof(eventAggregator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public void Info(string text) => Publish(NotificationKind.Info, text);

    /// <inheritdoc />
    public void Success(string text) => Publish(NotificationKind.Success, text);

    /// <inheritdoc />
    public void Warning(string text) => Publish(NotificationKind.Warning, text);

    /// <inheritdoc />
    public void Error(string text, Exception exception = null)
    {
        if (exception != null)
        {
            _logger.Error(text, exception);
        }
        else
        {
            _logger.Warning(text);
        }

        Publish(NotificationKind.Error, text);
    }

    private void Publish(NotificationKind kind, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        _eventAggregator.GetEvent<NotificationEvent>().Publish(new NotificationMessage(kind, text));
    }
}
