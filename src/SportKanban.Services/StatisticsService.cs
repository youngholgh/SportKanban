using SportKanban.Core.Contracts;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Services;

/// <summary>
/// Расчёт статистики тренировочного плана.
/// Класс не имеет состояния и не обращается к файлам, поэтому его легко
/// проверить модульными тестами.
/// </summary>
public sealed class StatisticsService : IStatisticsService
{
    /// <inheritdoc />
    public StatisticsReport Build(IReadOnlyCollection<Training> trainings, TrainingDateRange period = default)
    {
        if (!period.IsValid)
        {
            throw new ArgumentException("Начало периода не может быть позже его окончания.", nameof(period));
        }

        if (period.HasBounds && trainings != null)
        {
            trainings = trainings.Where(training => period.Includes(training.ScheduledDate)).ToArray();
        }

        if (trainings == null || trainings.Count == 0)
        {
            return BuildEmpty();
        }

        var total = trainings.Count;
        var totalMinutes = trainings.Sum(training => training.DurationMinutes);
        var completed = trainings.Where(training => training.Status == TrainingStatus.Completed).ToList();
        var completedMinutes = completed.Sum(training => training.DurationMinutes);

        return new StatisticsReport
        {
            TotalCount = total,
            CompletedCount = completed.Count,
            InProgressCount = trainings.Count(training => training.Status == TrainingStatus.InProgress),
            ScheduledCount = trainings.Count(training => training.Status == TrainingStatus.Scheduled),
            TotalMinutes = totalMinutes,
            CompletedMinutes = completedMinutes,
            AverageMinutes = total == 0 ? 0 : Math.Round((double)totalMinutes / total, 1),
            StrengthCount = trainings.Count(training => training.Sport == SportKind.Strength),
            HighPriorityCount = trainings.Count(training => training.Priority == TrainingPriority.High),
            CompletionPercent = Math.Round(completed.Count * 100.0 / total, 1),
            TotalTonnage = Math.Round(trainings.Sum(training => training.Tonnage), 1),
            BySport = BuildSportShares(trainings, total),
            ByIntensity = BuildIntensityShares(trainings, total),
            ByStatus = BuildStatusShares(trainings, total)
        };
    }

    private static StatisticsReport BuildEmpty() => new()
    {
        ByStatus = TrainingLookups.StatusOrder
            .Select(status => new StatusShare
            {
                Status = status,
                Title = TrainingLookups.TitleOf(status),
                Count = 0
            })
            .ToArray(),
        BySport = Array.Empty<SportShare>(),
        ByIntensity = Array.Empty<IntensityShare>()
    };

    private static IReadOnlyList<SportShare> BuildSportShares(
        IReadOnlyCollection<Training> trainings,
        int total) =>
        trainings
            .GroupBy(training => training.Sport)
            .Select(group => new SportShare
            {
                Sport = group.Key,
                Title = TrainingLookups.TitleOf(group.Key),
                Count = group.Count(),
                Percent = Math.Round(group.Count() * 100.0 / total, 1)
            })
            .OrderByDescending(share => share.Count)
            .ThenBy(share => share.Title)
            .ToArray();

    private static IReadOnlyList<IntensityShare> BuildIntensityShares(
        IReadOnlyCollection<Training> trainings,
        int total) =>
        trainings
            .GroupBy(training => training.Intensity)
            .Select(group => new IntensityShare
            {
                Intensity = group.Key,
                Title = TrainingLookups.TitleOf(group.Key),
                Count = group.Count(),
                Percent = Math.Round(group.Count() * 100.0 / total, 1)
            })
            .OrderByDescending(share => share.Intensity)
            .ToArray();

    private static IReadOnlyList<StatusShare> BuildStatusShares(
        IReadOnlyCollection<Training> trainings,
        int total) =>
        TrainingLookups.StatusOrder
            .Select(status =>
            {
                var count = trainings.Count(training => training.Status == status);
                return new StatusShare
                {
                    Status = status,
                    Title = TrainingLookups.TitleOf(status),
                    Count = count,
                    Percent = total == 0 ? 0 : Math.Round(count * 100.0 / total, 1)
                };
            })
            .ToArray();
}
