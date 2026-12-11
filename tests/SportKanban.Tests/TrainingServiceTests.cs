using System.IO;
using Prism.Events;
using SportKanban.Core.Contracts;
using SportKanban.Core.Events;
using SportKanban.Core.Models;
using SportKanban.Services;
using SportKanban.Services.Storage;
using Xunit;

namespace SportKanban.Tests;

/// <summary>
/// Проверка прикладного сервиса тренировок: создание, изменение, удаление,
/// перемещение между колонками, сохранение и загрузка данных.
/// </summary>
public sealed class TrainingServiceTests : IDisposable
{
    private readonly string _directory;
    private readonly string _filePath;
    private readonly FakeLogger _logger = new();
    private readonly EventAggregator _eventAggregator = new();

    public TrainingServiceTests()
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
            // Временный каталог: ошибка удаления не влияет на проверки.
        }
    }

    private TrainingService CreateService() =>
        new(new JsonTrainingRepository(_logger, _filePath), new TrainingValidator(), _eventAggregator, _logger);

    [Fact]
    public void Add_NewTraining_SetsIdentifierAndSavesFile()
    {
        var service = CreateService();

        var added = service.Add(TestData.Strength());

        Assert.NotEqual(Guid.Empty, added.Id);
        Assert.True(File.Exists(_filePath));
        Assert.Single(service.GetAll());
    }

    [Fact]
    public void Add_WithoutTitle_ThrowsValidationException()
    {
        var service = CreateService();
        var training = TestData.Strength();
        training.Title = string.Empty;

        Assert.Throws<TrainingValidationException>(() => service.Add(training));
        Assert.Empty(service.GetAll());
    }

    [Fact]
    public void Add_PublishesChangedEvent()
    {
        var service = CreateService();
        TrainingChangeKind? receivedKind = null;
        _eventAggregator.GetEvent<TrainingsChangedEvent>()
            .Subscribe(args => receivedKind = args.Kind);

        service.Add(TestData.Strength());

        Assert.Equal(TrainingChangeKind.Added, receivedKind);
    }

    [Fact]
    public void Update_ChangesFieldsAndKeepsCreationDate()
    {
        var service = CreateService();
        var added = service.Add(TestData.Strength());
        var createdAt = added.CreatedAt;
        var edited = added.Copy();
        edited.Title = "Жим лёжа на наклонной скамье";
        edited.DurationMinutes = 75;

        var updated = service.Update(edited);

        Assert.Equal("Жим лёжа на наклонной скамье", updated.Title);
        Assert.Equal(75, updated.DurationMinutes);
        Assert.Equal(createdAt, updated.CreatedAt);
    }

    [Fact]
    public void Delete_RemovesTrainingFromPlan()
    {
        var service = CreateService();
        var added = service.Add(TestData.Strength());

        service.Delete(added.Id);

        Assert.Empty(service.GetAll());
    }

    [Fact]
    public void Move_ToCompletedColumn_SetsCompletionDate()
    {
        var service = CreateService();
        var added = service.Add(TestData.Strength());

        service.Move(added.Id, TrainingStatus.Completed, 0);

        var stored = service.GetById(added.Id);
        Assert.Equal(TrainingStatus.Completed, stored.Status);
        Assert.NotNull(stored.CompletedAt);
    }

    [Fact]
    public void Move_BackFromCompletedColumn_ClearsCompletionDate()
    {
        var service = CreateService();
        service.Add(TestData.Strength("Растяжка", TrainingStatus.Completed));
        var completed = service.GetAll().First();

        service.Move(completed.Id, TrainingStatus.Selected, 0);

        Assert.Null(service.GetById(completed.Id).CompletedAt);
        Assert.Equal(completed.Title, service.GetById(completed.Id).Title);
    }

    [Fact]
    public void GetAll_AfterNewServiceInstance_LoadsDataFromFile()
    {
        var first = CreateService();
        first.Add(TestData.Strength());
        first.Add(TestData.Cardio());

        var second = CreateService();

        Assert.Equal(2, second.GetAll().Count);
    }

    [Fact]
    public void Move_WithinColumn_ChangesOrder()
    {
        var service = CreateService();
        var firstTraining = service.Add(TestData.Strength("Первая"));
        var secondTraining = service.Add(TestData.Strength("Вторая"));

        service.Move(secondTraining.Id, TrainingStatus.Backlog, 0);

        var items = service.GetAll();
        Assert.Equal("Вторая", items[0].Title);
        Assert.Equal("Первая", items[1].Title);
        Assert.Equal(0, items[0].Order);
        Assert.Equal(1, items[1].Order);
        Assert.NotEqual(firstTraining.Id, items[0].Id);
    }

    [Fact]
    public void SaveAs_WritesPlanToNewFile()
    {
        var service = CreateService();
        service.Add(TestData.Strength());
        var newPath = Path.Combine(_directory, "plan-copy.json");

        service.SaveAs(newPath);

        Assert.True(File.Exists(newPath));
        Assert.Equal(newPath, service.StoragePath);
    }

    [Theory]
    [InlineData(TrainingChangeKind.Added)]
    [InlineData(TrainingChangeKind.Updated)]
    [InlineData(TrainingChangeKind.Deleted)]
    [InlineData(TrainingChangeKind.Moved)]
    public void FailedSave_KeepsTrainingsAndDoesNotPublishChange(TrainingChangeKind kind)
    {
        var service = CreateService();
        var first = service.Add(TestData.Strength());
        var second = service.Add(TestData.Strength("Вторая тренировка"));
        var lastSavedAt = service.LastSavedAt;
        var changed = false;
        service.Changed += (_, _) => changed = true;

        // Каталог на месте временного файла блокирует атомарную запись.
        Directory.CreateDirectory(_filePath + ".tmp");
        var edited = first.Copy();
        edited.Title = "Новое название";

        Assert.Throws<TrainingStorageException>(() =>
        {
            switch (kind)
            {
                case TrainingChangeKind.Added: service.Add(TestData.Cardio()); break;
                case TrainingChangeKind.Updated: service.Update(edited); break;
                case TrainingChangeKind.Deleted: service.Delete(first.Id); break;
                case TrainingChangeKind.Moved: service.Move(first.Id, TrainingStatus.Completed, 0); break;
            }
        });

        var items = service.GetAll();
        Assert.Equal(new[] { first.Id, second.Id }, items.Select(item => item.Id));
        Assert.Equal(new[] { first.Order, second.Order }, items.Select(item => item.Order));
        Assert.Equal(first.Title, items[0].Title);
        Assert.Equal(first.Status, items[0].Status);
        Assert.Equal(first.ScheduledDate, items[0].ScheduledDate);
        Assert.Equal(first.CompletedAt, items[0].CompletedAt);
        Assert.Equal(first.UpdatedAt, items[0].UpdatedAt);
        Assert.Equal(lastSavedAt, service.LastSavedAt);
        Assert.False(changed);
        Assert.Equal(new[] { first.Id, second.Id }, CreateService().GetAll().Select(item => item.Id));
    }

    [Fact]
    public void SaveAs_WhenTargetDirectoryCannotBeCreated_KeepsOriginalPath()
    {
        var service = CreateService();
        service.Add(TestData.Strength());
        var lastSavedAt = service.LastSavedAt;
        var invalidPath = Path.Combine(_filePath, "copy.json");

        Assert.Throws<TrainingStorageException>(() => service.SaveAs(invalidPath));
        Assert.Equal(_filePath, service.StoragePath);
        Assert.Equal(lastSavedAt, service.LastSavedAt);

        service.Add(TestData.Cardio());
        Assert.Equal(2, CreateService().GetAll().Count);
    }
}
