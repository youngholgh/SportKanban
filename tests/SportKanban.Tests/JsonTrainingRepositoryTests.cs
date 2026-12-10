using System.IO;
using SportKanban.Core.Contracts;
using SportKanban.Services.Storage;
using Xunit;

namespace SportKanban.Tests;

/// <summary>
/// Проверка файлового хранилища: запись, чтение, обработка отсутствующего
/// и повреждённого файла.
/// </summary>
public sealed class JsonTrainingRepositoryTests : IDisposable
{
    private readonly string _directory;
    private readonly string _filePath;
    private readonly FakeLogger _logger = new();

    public JsonTrainingRepositoryTests()
    {
        _directory = Path.Combine(AppContext.BaseDirectory, "test-data", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _filePath = Path.Combine(_directory, "trainings.json");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, true);
        }
        catch (IOException)
        {
            // Каталог временный: ошибка удаления не влияет на результаты проверок.
        }
    }

    [Fact]
    public void SaveThenLoad_ReturnsSameTrainings()
    {
        var repository = new JsonTrainingRepository(_logger, _filePath);
        var source = new[] { TestData.Strength(), TestData.Cardio() };

        repository.Save(source);
        var result = repository.Load();

        Assert.Equal(2, result.Trainings.Count);
        Assert.Equal("Жим лёжа", result.Trainings[0].Title);
        Assert.Equal(80, result.Trainings[0].WeightKg);
        Assert.False(result.FileWasMissing);
    }

    [Fact]
    public void Load_WhenFileMissing_ReportsMissingAndEmptyList()
    {
        var repository = new JsonTrainingRepository(_logger, _filePath);

        var result = repository.Load();

        Assert.True(result.FileWasMissing);
        Assert.Empty(result.Trainings);
    }

    [Fact]
    public void Save_CreatesBackupOfPreviousVersion()
    {
        var repository = new JsonTrainingRepository(_logger, _filePath);
        repository.Save(new[] { TestData.Strength() });
        repository.Save(new[] { TestData.Cardio() });

        Assert.True(File.Exists(repository.BackupPath));
        Assert.True(File.Exists(_filePath));
    }

    [Fact]
    public void Load_WhenFileCorrupted_SavesCopyAndReturnsEmptyList()
    {
        var repository = new JsonTrainingRepository(_logger, _filePath);
        File.WriteAllText(_filePath, "{ это не json }");

        var result = repository.Load();

        Assert.Empty(result.Trainings);
        Assert.False(string.IsNullOrWhiteSpace(result.Warning));
        Assert.True(File.Exists(result.CorruptedFileBackupPath));
    }

    [Fact]
    public void Load_WhenFileEmpty_ReturnsEmptyListWithoutWarning()
    {
        var repository = new JsonTrainingRepository(_logger, _filePath);
        File.WriteAllText(_filePath, string.Empty);

        var result = repository.Load();

        Assert.Empty(result.Trainings);
        Assert.Null(result.Warning);
    }

    [Fact]
    public void Load_WhenMainFileCorrupted_RestoresFromBackup()
    {
        var repository = new JsonTrainingRepository(_logger, _filePath);
        repository.Save(new[] { TestData.Strength() });
        repository.Save(new[] { TestData.Cardio() });
        File.WriteAllText(_filePath, "повреждённый файл");

        var result = repository.Load();

        Assert.True(result.UsedBackup);
        Assert.Single(result.Trainings);
        Assert.Equal("Жим лёжа", result.Trainings[0].Title);
    }

    [Fact]
    public void Save_WhenDirectoryMissing_CreatesIt()
    {
        var nestedPath = Path.Combine(_directory, "nested", "trainings.json");
        var repository = new JsonTrainingRepository(_logger, nestedPath);

        repository.Save(new[] { TestData.Strength() });

        Assert.True(File.Exists(nestedPath));
    }
}
