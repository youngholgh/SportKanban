namespace SportKanban.Core.Infrastructure;

/// <summary>
/// Тексты сообщений для пользователя. Собраны в одном классе, чтобы
/// сервисы и модели представления не дублировали строки (принцип DRY)
/// и чтобы формулировки можно было изменить в одном месте.
/// </summary>
public static class AppMessages
{
    /// <summary>Название программы.</summary>
    public const string ApplicationTitle = "Канбан-доска Спорт";

    /// <summary>Подзаголовок программы.</summary>
    public const string ApplicationSubtitle = "Планировщик тренировок";

    /// <summary>Сообщение о первом запуске, когда файл данных ещё не создан.</summary>
    public const string FirstRunInfo =
        "Файл данных не найден. Создан новый тренировочный план.";

    /// <summary>Сообщение о переключении на другой файл данных.</summary>
    public static string StorageSwitched(string path) =>
        $"Рабочий файл изменён: {path}";

    /// <summary>Сообщение о сохранении данных в файл.</summary>
    public static string DataSaved(int count) =>
        $"Данные сохранены в файл. Записей в плане: {count}.";

    /// <summary>Сообщение о невозможности сохранить данные.</summary>
    public static string SaveFailed(string path) =>
        $"Не удалось сохранить данные в файл {path}. Изменения остались только в памяти.";

    /// <summary>Сообщение о невозможности прочитать файл данных.</summary>
    public static string LoadFailed(string path) =>
        $"Не удалось прочитать файл данных {path}.";

    /// <summary>Сообщение о том, что повреждённый файл сохранён отдельно.</summary>
    public static string CorruptedFileBackup(string backupPath) =>
        $"Файл данных повреждён. Его копия сохранена как {backupPath}. Начат новый план тренировок.";

    /// <summary>Сообщение о загрузке данных из резервной копии.</summary>
    public static string BackupRestored(string backupPath) =>
        $"Основной файл данных повреждён. Данные загружены из резервной копии {backupPath}.";

    /// <summary>Сообщение о добавлении тренировки.</summary>
    public static string TrainingAdded(string title) => $"Тренировка «{title}» добавлена в план.";

    /// <summary>Сообщение об изменении тренировки.</summary>
    public static string TrainingUpdated(string title) => $"Тренировка «{title}» изменена.";

    /// <summary>Сообщение об удалении тренировки.</summary>
    public static string TrainingDeleted(string title) => $"Тренировка «{title}» удалена.";

    /// <summary>Сообщение о перемещении тренировки в другую колонку.</summary>
    public static string TrainingMoved(string title, string column) =>
        $"Тренировка «{title}» перемещена в колонку «{column}».";

    /// <summary>Сообщение о некорректно заполненных данных тренировки.</summary>
    public const string ValidationFailed =
        "Тренировка не сохранена: исправьте отмеченные поля.";

    /// <summary>Сообщение о невозможности выполнить действие.</summary>
    public const string OperationFailed = "Не удалось выполнить действие.";

    /// <summary>Заголовок ошибки чтения файла.</summary>
    public const string StorageErrorTitle = "Ошибка работы с файлом данных";

    /// <summary>Сообщение о сбросе фильтров.</summary>
    public const string FiltersReset = "Фильтры сброшены.";

    /// <summary>Сообщение о том, что список тренировок пуст.</summary>
    public const string NoTrainingsYet =
        "Пока нет ни одной тренировки. Нажмите «+» в колонке, чтобы создать первую.";

    /// <summary>Текст подтверждения удаления тренировки.</summary>
    public static string ConfirmDelete(string title) =>
        $"Удалить тренировку «{title}»? Действие нельзя отменить.";

    /// <summary>Сообщение о критической ошибке приложения.</summary>
    public const string UnexpectedError =
        "Произошла непредвиденная ошибка. Подробности записаны в журнал приложения.";

    /// <summary>Сообщение о недоступности файла журнала.</summary>
    public static string LogUnavailable(string path) =>
        $"Сведения об ошибке не удалось записать в журнал {path}.";

    /// <summary>Сообщение о запуске без доступа к каталогу данных по умолчанию.</summary>
    public static string DataDirectoryFallback(string path) =>
        $"Каталог данных по умолчанию недоступен. Данные сохраняются в каталог {path}.";
}
