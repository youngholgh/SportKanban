using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SportKanban.Core.Converters;

/// <summary>
/// Показывает элемент, если строка не пуста.
/// Используется для скрытия необязательных полей карточки и формы.
/// </summary>
public sealed class StringToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("Обратное преобразование видимости не поддерживается.");
}

/// <summary>
/// Показывает элемент, если строка пуста. Применяется для подсказки
/// в поле поиска, когда пользователь ещё ничего не ввёл.
/// </summary>
public sealed class StringEmptyToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        string.IsNullOrWhiteSpace(value as string) ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("Обратное преобразование видимости не поддерживается.");
}

/// <summary>
/// Показывает элемент, если логическое значение равно false.
/// Используется для скрытия списка карточек в пустой колонке.
/// </summary>
public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool flag && flag ? Visibility.Collapsed : Visibility.Visible;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("Обратное преобразование видимости не поддерживается.");
}
