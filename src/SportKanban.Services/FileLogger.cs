using System.IO;
using System.Text;
using SportKanban.Core.Contracts;
using SportKanban.Core.Infrastructure;

namespace SportKanban.Services;

/// <summary>
/// Простой журнал работы приложения в текстовом файле.
/// Журналирование не должно нарушать работу программы, поэтому:
/// каталог журнала создаётся терпимо к ошибкам доступа;
/// любая ошибка записи подавляется;
/// при недоступном каталоге приложение продолжает работать без файла журнала
/// (свойство <see cref="IsAvailable"/> равно false).
/// </summary>
public sealed class FileLogger : IAppLogger
{
    private readonly object _sync = new();

    /// <summary>Создание журнала по пути по умолчанию.</summary>
    public FileLogger()
        : this(AppDataPaths.LogFile)
    {
    }

    /// <summary>Создание журнала по указанному пути.</summary>
    public FileLogger(string logFilePath)
    {
        if (string.IsNullOrWhiteSpace(logFilePath))
        {
            throw new ArgumentException("Путь к файлу журнала не может быть пустым.", nameof(logFilePath));
        }

        LogFilePath = Path.GetFullPath(logFilePath);
        EnsureDirectory();
    }

    /// <inheritdoc />
    public string LogFilePath { get; }

    /// <summary>
    /// Признак того, что каталог журнала доступен и записи выполняются.
    /// Если каталог недоступен, сообщения просто отбрасываются.
    /// </summary>
    public bool IsAvailable { get; private set; }

    /// <inheritdoc />
    public void Info(string message) => Write("INFO", message, null);

    /// <inheritdoc />
    public void Warning(string message) => Write("WARN", message, null);

    /// <inheritdoc />
    public void Error(string message, Exception exception = null) => Write("ERROR", message, exception);

    private void EnsureDirectory()
    {
        try
        {
            var directory = Path.GetDirectoryName(LogFilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            IsAvailable = true;
        }
        catch (Exception)
        {
            // Каталог недоступен: работаем без файла журнала.
            IsAvailable = false;
        }
    }

    private void Write(string level, string message, Exception exception)
    {
        if (!IsAvailable)
        {
            // Каталог мог стать доступным позже (например, после подключения диска).
            EnsureDirectory();
            if (!IsAvailable)
            {
                return;
            }
        }

        try
        {
            var builder = new StringBuilder();
            builder.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            builder.Append(" [").Append(level).Append("] ");
            builder.Append(message);
            if (exception != null)
            {
                builder.AppendLine();
                // Полное описание сохраняет цепочку вложенных исключений и стек,
                // что упрощает разбор причин сбоя.
                builder.Append(exception);
            }

            lock (_sync)
            {
                File.AppendAllText(LogFilePath, builder.ToString() + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch (Exception)
        {
            // Журнал не должен приводить к падению приложения.
            IsAvailable = false;
        }
    }
}
