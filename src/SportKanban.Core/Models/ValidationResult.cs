namespace SportKanban.Core.Models;

/// <summary>
/// Одно замечание к данным тренировки, полученное при проверке.
/// </summary>
public sealed class ValidationIssue
{
    /// <summary>Создание замечания.</summary>
    public ValidationIssue(string propertyName, string message)
    {
        PropertyName = propertyName;
        Message = message;
    }

    /// <summary>Имя свойства модели, к которому относится замечание.</summary>
    public string PropertyName { get; }

    /// <summary>Текст замечания для пользователя.</summary>
    public string Message { get; }

    /// <summary>Текстовое представление замечания.</summary>
    public override string ToString() => Message;
}

/// <summary>
/// Результат проверки тренировки перед сохранением.
/// </summary>
public sealed class ValidationResult
{
    private static readonly ValidationResult Success = new(Array.Empty<ValidationIssue>());

    /// <summary>Создание результата проверки.</summary>
    public ValidationResult(IReadOnlyList<ValidationIssue> issues)
    {
        Issues = issues ?? Array.Empty<ValidationIssue>();
    }

    /// <summary>Список найденных замечаний.</summary>
    public IReadOnlyList<ValidationIssue> Issues { get; }

    /// <summary>Признак того, что данные корректны.</summary>
    public bool IsValid => Issues.Count == 0;

    /// <summary>Объединённый текст всех замечаний.</summary>
    public string Message => string.Join(Environment.NewLine, Issues.Select(issue => issue.Message));

    /// <summary>Результат успешной проверки.</summary>
    public static ValidationResult Valid() => Success;
}
