namespace SportKanban.Core.Models;

/// <summary>
/// Элемент справочника: пара «значение — отображаемое название».
/// Используется для наполнения списков выбора в интерфейсе,
/// чтобы представление не содержало текстов предметной области.
/// </summary>
/// <typeparam name="TValue">Тип значения перечисления.</typeparam>
public sealed class LookupItem<TValue>
{
    /// <summary>Создание элемента справочника.</summary>
    public LookupItem(TValue value, string title)
    {
        Value = value;
        Title = title;
    }

    /// <summary>Значение перечисления.</summary>
    public TValue Value { get; }

    /// <summary>Название для отображения пользователю.</summary>
    public string Title { get; }

    /// <summary>Текстовое представление элемента (используется в отладочном выводе).</summary>
    public override string ToString() => Title;
}
