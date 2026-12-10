using System.Windows;
using SportKanban.Core.Contracts;

namespace SportKanban.Services;

/// <summary>
/// Подтверждение действий пользователя стандартным диалогом Windows.
/// </summary>
public sealed class ConfirmationService : IConfirmationService
{
    /// <inheritdoc />
    public bool Confirm(string title, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        var result = MessageBox.Show(
            message,
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);

        return result == MessageBoxResult.Yes;
    }
}
