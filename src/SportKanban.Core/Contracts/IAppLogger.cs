namespace SportKanban.Core.Contracts;

/// <summary>
/// Журналирование работы приложения в текстовый файл.
/// </summary>
public interface IAppLogger
{
    /// <summary>Путь к файлу журнала.</summary>
    string LogFilePath { get; }

    /// <summary>Информационная запись.</summary>
    void Info(string message);

    /// <summary>Предупреждение.</summary>
    void Warning(string message);

    /// <summary>Запись об ошибке с необязательным исключением.</summary>
    void Error(string message, Exception exception = null);
}
