using System.Windows.Media;
using System.Windows.Threading;
using Prism.Events;
using Prism.Mvvm;
using SportKanban.Core.Events;
using SportKanban.Core.Infrastructure;

namespace SportKanban.Desktop.ViewModels;

/// <summary>
/// Модель представления области уведомлений. Подписывается на событие
/// уведомлений и показывает сообщение на несколько секунд, после чего
/// автоматически скрывает его.
/// </summary>
public sealed class NotificationHostViewModel : BindableBase
{
    private readonly DispatcherTimer _hideTimer;

    private string _title = string.Empty;
    private string _text = string.Empty;
    private Brush _accentBrush = Palette.ToBrush(Palette.Accent);
    private bool _isVisible;

    /// <summary>Создание модели представления уведомлений.</summary>
    public NotificationHostViewModel(IEventAggregator eventAggregator)
    {
        if (eventAggregator == null)
        {
            throw new ArgumentNullException(nameof(eventAggregator));
        }

        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        _hideTimer.Tick += (sender, args) =>
        {
            _hideTimer.Stop();
            IsVisible = false;
        };

        eventAggregator
            .GetEvent<NotificationEvent>()
            .Subscribe(Show, ThreadOption.UIThread);
    }

    /// <summary>Признак видимости уведомления.</summary>
    public bool IsVisible
    {
        get => _isVisible;
        private set => SetProperty(ref _isVisible, value);
    }

    /// <summary>Заголовок уведомления.</summary>
    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    /// <summary>Текст уведомления.</summary>
    public string Text
    {
        get => _text;
        private set => SetProperty(ref _text, value);
    }

    /// <summary>Цвет полосы уведомления, зависящий от его вида.</summary>
    public Brush AccentBrush
    {
        get => _accentBrush;
        private set => SetProperty(ref _accentBrush, value);
    }

    private void Show(NotificationMessage message)
    {
        if (message == null)
        {
            return;
        }

        Title = message.Title;
        Text = message.Text;
        AccentBrush = Palette.ToBrush(Palette.NotificationColor(message.Kind));
        IsVisible = true;

        _hideTimer.Stop();
        _hideTimer.Start();
    }
}
