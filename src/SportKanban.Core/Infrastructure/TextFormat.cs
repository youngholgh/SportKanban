namespace SportKanban.Core.Infrastructure;

/// <summary>
/// Форматирование значений предметной области для интерфейса.
/// Единые правила оформления даты и продолжительности используются
/// карточками доски, диалоговыми окнами и отчётом статистики (принцип DRY).
/// </summary>
public static class TextFormat
{
    private static readonly string[] MonthNames =
    {
        "янв", "фев", "мар", "апр", "мая", "июн", "июл", "авг", "сен", "окт", "ноя", "дек"
    };

    /// <summary>Продолжительность в минутах в виде «45 мин» или «1 ч 30 мин».</summary>
    public static string Duration(int minutes)
    {
        if (minutes < 60)
        {
            return $"{minutes} мин";
        }

        var hours = minutes / 60;
        var rest = minutes % 60;
        return rest == 0 ? $"{hours} ч" : $"{hours} ч {rest} мин";
    }

    /// <summary>Дата в виде «12 июн 2026».</summary>
    public static string Date(DateTime? date)
    {
        if (!date.HasValue)
        {
            return "Дата не задана";
        }

        var value = date.Value;
        return $"{value.Day} {MonthNames[value.Month - 1]} {value.Year}";
    }

    /// <summary>Дата и время тренировки в виде «12 июн 2026, 18:30».</summary>
    public static string DateWithTime(DateTime? date, TimeSpan? time)
    {
        var text = Date(date);
        if (date.HasValue && time.HasValue)
        {
            text += ", " + time.Value.ToString(@"hh\:mm");
        }

        return text;
    }

    /// <summary>Дата и время события в виде «12.06.2026 18:30».</summary>
    public static string Timestamp(DateTime? moment) =>
        moment.HasValue ? moment.Value.ToString("dd.MM.yyyy HH:mm") : "—";

    /// <summary>Время в виде «18:30».</summary>
    public static string Time(TimeSpan? time) =>
        time.HasValue ? time.Value.ToString(@"hh\:mm") : "—";

    /// <summary>Дробное значение с одним знаком после запятой.</summary>
    public static string Number(double value) => value.ToString("0.#");
}
