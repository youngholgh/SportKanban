using System.Windows.Media;
using SportKanban.Core.Models;

namespace SportKanban.Core.Infrastructure;

/// <summary>
/// Цветовая палитра приложения. Цвета стадий, видов спорта, интенсивности
/// и приоритета заданы в одном месте, поэтому карточки доски, диаграммы
/// статистики и словари ресурсов используют согласованные значения.
/// </summary>
public static class Palette
{
    /// <summary>Цвет фона рабочей области.</summary>
    public const string Background = "#F1F4F9";

    /// <summary>Цвет поверхности карточки.</summary>
    public const string Surface = "#FFFFFF";

    /// <summary>Основной цвет интерфейса.</summary>
    public const string Accent = "#1F4E79";

    /// <summary>Цвет текста.</summary>
    public const string TextPrimary = "#1E293B";

    /// <summary>Цвет второстепенного текста.</summary>
    public const string TextSecondary = "#64748B";

    /// <summary>Цвет разделителей.</summary>
    public const string Divider = "#E2E8F0";

    /// <summary>Цвет успешного сообщения.</summary>
    public const string Success = "#2E7D5B";

    /// <summary>Цвет предупреждения.</summary>
    public const string Warning = "#B06A00";

    /// <summary>Цвет ошибки.</summary>
    public const string Error = "#C0392B";

    private static readonly Dictionary<string, Brush> BrushCache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly object Sync = new();

    /// <summary>Цвет стадии тренировочного процесса.</summary>
    public static string StatusColor(TrainingStatus status) => status switch
    {
        TrainingStatus.Backlog => "#5B6B8C",
        TrainingStatus.Scheduled => "#2A9D8F",
        TrainingStatus.Selected => "#7B61FF",
        TrainingStatus.InProgress => "#E76F51",
        TrainingStatus.Completed => "#43AA8B",
        _ => "#5B6B8C"
    };

    /// <summary>Цвет вида спорта.</summary>
    public static string SportColor(SportKind sport) => sport switch
    {
        SportKind.Strength => "#E63946",
        SportKind.Cardio => "#2A9D8F",
        SportKind.Functional => "#F4A261",
        SportKind.Stretching => "#8E7CC3",
        SportKind.Game => "#457B9D",
        SportKind.Swimming => "#1D9BF0",
        SportKind.MartialArts => "#B5179E",
        SportKind.Recovery => "#6C757D",
        _ => "#6C757D"
    };

    /// <summary>Цвет интенсивности нагрузки.</summary>
    public static string IntensityColor(TrainingIntensity intensity) => intensity switch
    {
        TrainingIntensity.Recovery => "#6C757D",
        TrainingIntensity.Low => "#2A9D8F",
        TrainingIntensity.Medium => "#C98900",
        TrainingIntensity.High => "#F4A261",
        TrainingIntensity.Max => "#E63946",
        _ => "#6C757D"
    };

    /// <summary>Цвет приоритета тренировки.</summary>
    public static string PriorityColor(TrainingPriority priority) => priority switch
    {
        TrainingPriority.Low => "#94A3B8",
        TrainingPriority.Medium => "#D97706",
        TrainingPriority.High => "#C0392B",
        _ => "#94A3B8"
    };

    /// <summary>Цвет уведомления по его виду.</summary>
    public static string NotificationColor(Events.NotificationKind kind) => kind switch
    {
        Events.NotificationKind.Success => "#2E7D5B",
        Events.NotificationKind.Warning => "#B06A00",
        Events.NotificationKind.Error => "#C0392B",
        _ => "#1F4E79"
    };

    /// <summary>Преобразование строки HTML-цвета в кисть (с кэшированием).</summary>
    public static Brush ToBrush(string htmlColor)
    {
        if (string.IsNullOrWhiteSpace(htmlColor))
        {
            return Brushes.Transparent;
        }

        lock (Sync)
        {
            if (BrushCache.TryGetValue(htmlColor, out var cached))
            {
                return cached;
            }

            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(htmlColor));
            brush.Freeze();
            BrushCache[htmlColor] = brush;
            return brush;
        }
    }
}
