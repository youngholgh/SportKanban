using System.IO;

namespace SportKanban.Core.Infrastructure;

/// <summary>
/// Пути к файлам приложения. Каталог данных по умолчанию расположен в профиле
/// пользователя, поэтому данные сохраняются между запусками и не теряются
/// при переустановке программы. Для переносимого режима (например, запуск
/// с флеш-накопителя) каталог можно переопределить переменной среды
/// SPORTKANBAN_DATA.
///
/// Каталог определяется один раз за запуск. Если основной каталог недоступен
/// для записи, приложение последовательно переходит к следующему кандидату,
/// поэтому отсутствие доступа к профилю пользователя не приводит к отказу
/// программы запускаться.
/// </summary>
public static class AppDataPaths
{
    /// <summary>Имя переменной среды, переопределяющей каталог данных.</summary>
    public const string DataDirectoryVariable = "SPORTKANBAN_DATA";

    /// <summary>Имя файла с данными тренировок.</summary>
    public const string DataFileName = "trainings.json";

    /// <summary>Имя базы данных по умолчанию.</summary>
    public const string DatabaseFileName = "sportkanban.db";

    /// <summary>Имя каталога приложения в профиле пользователя.</summary>
    public const string ApplicationDirectoryName = "SportKanban";

    private static readonly Lazy<string> DirectoryHolder = new(ResolveDataDirectory);

    /// <summary>Каталог, в котором хранятся данные и журнал работы приложения.</summary>
    public static string DataDirectory => DirectoryHolder.Value;

    /// <summary>Путь к файлу данных тренировок по умолчанию.</summary>
    public static string TrainingsFile => Path.Combine(DataDirectory, DataFileName);

    /// <summary>Путь к базе данных тренировок по умолчанию.</summary>
    public static string DatabaseFile => Path.Combine(DataDirectory, DatabaseFileName);

    /// <summary>Каталог журналов.</summary>
    public static string LogDirectory => Path.Combine(DataDirectory, "logs");

    /// <summary>Путь к файлу журнала работы приложения.</summary>
    public static string LogFile => Path.Combine(LogDirectory, "sportkanban.log");

    /// <summary>
    /// Создаёт каталог данных, если он ещё не существует.
    /// Ошибка доступа не приводит к исключению: работоспособность программы
    /// важнее наличия каталога.
    /// </summary>
    public static void EnsureDataDirectory()
    {
        TryPrepare(DataDirectory);
    }

    /// <summary>
    /// Проверяет, можно ли использовать каталог для хранения данных:
    /// создаёт его и записывает пробный файл.
    /// </summary>
    internal static bool TryPrepare(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(directory);

            var probePath = Path.Combine(directory, ".write-check");
            File.WriteAllText(probePath, "ok");
            File.Delete(probePath);
            return true;
        }
        catch (Exception)
        {
            // Каталог недоступен для записи: переходим к следующему варианту.
            return false;
        }
    }

    private static string ResolveDataDirectory()
    {
        foreach (var candidate in GetCandidates())
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(candidate.Trim());
            }
            catch (Exception)
            {
                // Некорректный путь (недопустимые символы, слишком длинная строка).
                continue;
            }

            if (TryPrepare(fullPath))
            {
                return fullPath;
            }
        }

        // Последний рубеж: временный каталог пользователя существует всегда.
        var fallback = Path.Combine(Path.GetTempPath(), ApplicationDirectoryName);
        TryPrepare(fallback);
        return fallback;
    }

    private static IEnumerable<string> GetCandidates()
    {
        yield return Environment.GetEnvironmentVariable(DataDirectoryVariable);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (!string.IsNullOrWhiteSpace(appData))
        {
            yield return Path.Combine(appData, ApplicationDirectoryName);
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            yield return Path.Combine(localAppData, ApplicationDirectoryName);
        }

        // Переносимый режим: каталог рядом с исполняемым файлом.
        yield return Path.Combine(AppContext.BaseDirectory, "data");

        yield return Path.Combine(Path.GetTempPath(), ApplicationDirectoryName);
    }
}
