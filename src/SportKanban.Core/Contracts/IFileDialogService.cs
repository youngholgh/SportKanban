namespace SportKanban.Core.Contracts;

/// <summary>
/// Выбор файлов средствами операционной системы.
/// Вынесен в сервис, чтобы модель представления не обращалась к диалогам напрямую.
/// </summary>
public interface IFileDialogService
{
    /// <summary>Диалог выбора файла данных. Возвращает null, если пользователь отказался.</summary>
    string PickDataFileToOpen(string title);

    /// <summary>Диалог выбора места сохранения файла данных. Возвращает null, если пользователь отказался.</summary>
    string PickDataFileToSave(string title, string suggestedFileName, bool databaseOnly = false);

    /// <summary>Диалог экспорта отчёта в CSV. Возвращает null при отмене.</summary>
    string PickCsvFileToSave(string title, string suggestedFileName);
}
