using SportKanban.Core.Contracts;
using SportKanban.Core.Models;

namespace SportKanban.Tests;

/// <summary>
/// Журнал для тестов: сохраняет записи в памяти.
/// </summary>
internal sealed class FakeLogger : IAppLogger
{
    public List<string> Messages { get; } = new();

    public string LogFilePath => "memory";

    public void Info(string message) => Messages.Add("INFO " + message);

    public void Warning(string message) => Messages.Add("WARN " + message);

    public void Error(string message, Exception exception = null) =>
        Messages.Add("ERROR " + message + (exception == null ? string.Empty : " | " + exception.Message));
}

/// <summary>
/// Набор тренировок для тестов.
/// </summary>
internal static class TestData
{
    public static Training Strength(string title = "Жим лёжа", TrainingStatus status = TrainingStatus.Backlog) =>
        new()
        {
            Title = title,
            Sport = SportKind.Strength,
            Intensity = TrainingIntensity.High,
            Priority = TrainingPriority.High,
            Status = status,
            ScheduledDate = status == TrainingStatus.Backlog ? null : new DateTime(2026, 6, 12),
            DurationMinutes = 60,
            Sets = 4,
            Reps = 10,
            WeightKg = 80
        };

    public static Training Cardio(string title = "Кросс 5 км") =>
        new()
        {
            Title = title,
            Sport = SportKind.Cardio,
            Intensity = TrainingIntensity.Medium,
            Priority = TrainingPriority.Medium,
            Status = TrainingStatus.Scheduled,
            ScheduledDate = new DateTime(2026, 6, 13),
            DurationMinutes = 45,
            StartTime = new TimeSpan(18, 30, 0)
        };

    public static Training Flexibility(string title = "Растяжка") =>
        new()
        {
            Title = title,
            Sport = SportKind.Stretching,
            Intensity = TrainingIntensity.Low,
            Priority = TrainingPriority.Low,
            Status = TrainingStatus.Completed,
            ScheduledDate = new DateTime(2026, 6, 10),
            DurationMinutes = 30,
            CompletedAt = new DateTime(2026, 6, 10, 20, 0, 0)
        };
}
