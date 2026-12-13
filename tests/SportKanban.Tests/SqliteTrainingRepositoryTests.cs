using System.IO;
using Prism.Events;
using SportKanban.Core.Contracts;
using SportKanban.Core.Models;
using SportKanban.Services;
using SportKanban.Services.Storage;
using Xunit;

namespace SportKanban.Tests;

public sealed class SqliteTrainingRepositoryTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("SportKanban-").FullName;
    private readonly FakeLogger _logger = new();

    private string DatabasePath => Path.Combine(_directory, "sportkanban.db");
    private string JsonPath => Path.Combine(_directory, "trainings.json");

    [Fact]
    public void SaveAndLoad_PreservesTrainingFieldsAndOptionalValues()
    {
        var training = TestData.Strength("Тренировка 'А'", TrainingStatus.Completed);
        training.Description = "Описание";
        training.Notes = null;
        training.StartTime = new TimeSpan(18, 30, 0).Add(TimeSpan.FromTicks(5));
        training.WeightKg = 82.5;
        training.CreatedAt = new DateTime(2026, 6, 12, 16, 0, 0, DateTimeKind.Utc).AddTicks(1234);
        training.CompletedAt = new DateTime(2026, 6, 12, 20, 0, 0);
        training.Order = 4;
        var cardio = TestData.Cardio();

        CreateRepository().Save(new[] { training, cardio });
        var items = CreateRepository().Load().Trainings;

        Assert.Equal(2, items.Count);
        var stored = Assert.Single(items, item => item.Id == training.Id);
        Assert.Equivalent(training, stored, strict: true);
        Assert.Equal(DateTimeKind.Utc, stored.CreatedAt.Kind);
        Assert.Equivalent(cardio, Assert.Single(items, item => item.Id == cardio.Id), strict: true);
    }

    [Fact]
    public void Save_WhenAnInsertFails_RollsBackTheWholePlan()
    {
        var repository = CreateRepository();
        var original = TestData.Cardio();
        var duplicate = TestData.Strength();
        repository.Save(new[] { original });

        Assert.Throws<TrainingStorageException>(() => repository.Save(new[] { duplicate, duplicate }));

        Assert.Equal(original.Id, Assert.Single(repository.Load().Trainings).Id);
    }

    [Fact]
    public void TrainingService_PersistsEditsMovesAndDeletionsAcrossRestarts()
    {
        var service = new TrainingService(CreateRepository(), new TrainingValidator(), new EventAggregator(), _logger);
        var first = service.Add(TestData.Strength("Первая"));
        var second = service.Add(TestData.Strength("Вторая"));
        var removed = service.Add(TestData.Cardio());

        first.Title = "Обновлённая тренировка";
        service.Update(first);
        service.Move(first.Id, TrainingStatus.Completed, 0);
        service.Move(second.Id, TrainingStatus.Completed, 0);
        service.Delete(removed.Id);

        var reopened = new TrainingService(CreateRepository(), new TrainingValidator(), new EventAggregator(), _logger);
        var items = reopened.GetAll();
        Assert.Equal(new[] { second.Id, first.Id }, items.Select(item => item.Id));
        Assert.Equal(new[] { 0, 1 }, items.Select(item => item.Order));
        Assert.Equal(first.Title, items[1].Title);
        Assert.All(items, item =>
        {
            Assert.Equal(TrainingStatus.Completed, item.Status);
            Assert.NotNull(item.CompletedAt);
        });
    }

    [Fact]
    public void FirstLoad_MigratesLegacyJsonOnce_AndLeavesSourceUnchanged()
    {
        var json = new JsonTrainingRepository(_logger, JsonPath);
        var original = TestData.Strength();
        json.Save(new[] { original });
        var source = File.ReadAllText(JsonPath);

        var result = CreateRepository().Load();

        Assert.Equal(original.Id, Assert.Single(result.Trainings).Id);
        Assert.Equal(source, File.ReadAllText(JsonPath));
        CreateRepository().Save(Array.Empty<Training>());
        Assert.Empty(CreateRepository().Load().Trainings);
    }

    [Fact]
    public void FirstLoad_WhenLegacyFileIsDamaged_CanRetryAfterBackupAppears()
    {
        const string brokenJson = "повреждённый JSON";
        File.WriteAllText(JsonPath, brokenJson);
        Assert.Throws<TrainingStorageException>(() => CreateRepository().Load());

        var original = TestData.Cardio();
        new JsonTrainingRepository(_logger, JsonPath + ".bak").Save(new[] { original });
        var result = CreateRepository().Load();

        Assert.Equal(original.Id, Assert.Single(result.Trainings).Id);
        Assert.Contains("резервной копии", result.Warning);
        Assert.Equal(brokenJson, File.ReadAllText(JsonPath));
    }

    [Fact]
    public void ImportAndExport_KeepPlansSeparate_AndOnlySwitchStorageOnSuccessfulImport()
    {
        var service = new TrainingService(CreateRepository(), new TrainingValidator(), new EventAggregator(), _logger);
        var original = service.Add(TestData.Strength());
        var source = Path.Combine(_directory, "source.json");
        var imported = TestData.Cardio();
        new JsonTrainingRepository(_logger, source).Save(new[] { imported });

        Assert.Throws<TrainingStorageException>(() => service.ImportJson(source, DatabasePath));
        Assert.Equal(DatabasePath, service.StoragePath);
        Assert.Equal(original.Id, Assert.Single(service.GetAll()).Id);

        var destination = Path.Combine(_directory, "imported.db");
        service.ImportJson(source, destination);
        Assert.Equal(destination, service.StoragePath);
        Assert.Equal(imported.Id, Assert.Single(service.GetAll()).Id);
        Assert.Equal(original.Id, Assert.Single(CreateRepository().Load().Trainings).Id);

        var exported = Path.Combine(_directory, "exported.json");
        service.ExportJson(exported);
        Assert.Equal(destination, service.StoragePath);
        Assert.Equal(imported.Id, Assert.Single(new JsonTrainingRepository(_logger, exported).Load().Trainings).Id);
    }

    [Fact]
    public void Reload_WhenDatabaseIsInvalid_KeepsTheWorkingPlan()
    {
        var service = new TrainingService(CreateRepository(), new TrainingValidator(), new EventAggregator(), _logger);
        var original = service.Add(TestData.Strength());
        var invalidDatabase = Path.Combine(_directory, "invalid.db");
        File.WriteAllText(invalidDatabase, "не база данных");

        Assert.Throws<TrainingStorageException>(() => service.Reload(invalidDatabase));

        Assert.Equal(DatabasePath, service.StoragePath);
        Assert.Equal(original.Id, Assert.Single(service.GetAll()).Id);
    }

    private SqliteTrainingRepository CreateRepository() => new(_logger, DatabasePath, JsonPath);

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
