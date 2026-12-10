using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Modules.Statistics.Converters;

/// <summary>
/// Подбирает цвет полосы диаграммы по типу доли: вид спорта, интенсивность
/// или стадия доски. Благодаря этому разметка не содержит цветовых констант.
/// </summary>
public sealed class ShareToBrushConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        SportShare sport => Palette.ToBrush(Palette.SportColor(sport.Sport)),
        IntensityShare intensity => Palette.ToBrush(Palette.IntensityColor(intensity.Intensity)),
        StatusShare status => Palette.ToBrush(Palette.StatusColor(status.Status)),
        _ => Palette.ToBrush(Palette.TextSecondary)
    };

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("Обратное преобразование цвета не поддерживается.");
}
