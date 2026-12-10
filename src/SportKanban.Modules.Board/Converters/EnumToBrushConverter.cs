using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Modules.Board.Converters;

/// <summary>
/// Преобразует значение перечисления предметной области в кисть палитры.
/// Параметр конвертера задаёт, какое соответствие использовать:
/// «Status», «Sport», «Intensity» или «Priority».
/// </summary>
public sealed class EnumToBrushConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var key = parameter as string ?? "Status";

        return key switch
        {
            "Sport" when value is SportKind sport => Palette.ToBrush(Palette.SportColor(sport)),
            "Intensity" when value is TrainingIntensity intensity => Palette.ToBrush(Palette.IntensityColor(intensity)),
            "Priority" when value is TrainingPriority priority => Palette.ToBrush(Palette.PriorityColor(priority)),
            "Status" when value is TrainingStatus status => Palette.ToBrush(Palette.StatusColor(status)),
            _ => Palette.ToBrush(Palette.TextSecondary)
        };
    }

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("Обратное преобразование цвета не поддерживается.");
}
