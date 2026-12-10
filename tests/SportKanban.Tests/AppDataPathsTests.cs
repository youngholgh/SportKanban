using System.IO;
using SportKanban.Core.Infrastructure;
using SportKanban.Services;
using Xunit;

namespace SportKanban.Tests;

/// <summary>
/// Проверки устойчивости приложения к недоступному каталогу данных.
/// Отсутствие доступа к профилю пользователя не должно приводить к отказу
/// программы запускаться: пути выбираются из списка кандидатов, а журнал
/// при недоступном каталоге просто не ведётся.
/// </summary>
public class AppDataPathsTests
{
    [Fact]
    public void DataDirectory_IsAbsoluteAndCreated()
    {
        AppDataPaths.EnsureDataDirectory();

        Assert.True(Path.IsPathRooted(AppDataPaths.DataDirectory));
        Assert.True(Directory.Exists(AppDataPaths.DataDirectory));
    }

    [Fact]
    public void DataFiles_AreLocatedInsideDataDirectory()
    {
        var directory = AppDataPaths.DataDirectory;

        Assert.Equal(Path.Combine(directory, AppDataPaths.DataFileName), AppDataPaths.TrainingsFile);
        Assert.Equal(Path.Combine(directory, "logs"), AppDataPaths.LogDirectory);
        Assert.StartsWith(Path.Combine(directory, "logs"), AppDataPaths.LogFile);
    }

    [Fact]
    public void FileLogger_UnavailableDirectory_DoesNotThrowAndStaysSilent()
    {
        var blocker = Path.Combine(AppDataPaths.DataDirectory, "blocker-" + Guid.NewGuid().ToString("N") + ".tmp");
        File.WriteAllText(blocker, "not a directory");

        try
        {
            // Путь проходит через файл, поэтому каталог создать невозможно.
            var logger = new FileLogger(Path.Combine(blocker, "logs", "sportkanban.log"));

            Assert.False(logger.IsAvailable);
            logger.Info("сообщение");
            logger.Warning("предупреждение");
            logger.Error("ошибка", new InvalidOperationException("причина"));
        }
        finally
        {
            File.Delete(blocker);
        }
    }

    [Fact]
    public void FileLogger_AvailableDirectory_WritesRecord()
    {
        var directory = Path.Combine(AppDataPaths.DataDirectory, "log-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "sportkanban.log");

        try
        {
            var logger = new FileLogger(path);
            logger.Info("проверка записи");

            Assert.True(logger.IsAvailable);
            Assert.True(File.Exists(path));
            Assert.Contains("проверка записи", File.ReadAllText(path));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
