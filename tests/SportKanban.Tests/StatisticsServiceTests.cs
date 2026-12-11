using SportKanban.Core.Models;
using SportKanban.Services;
using Xunit;

namespace SportKanban.Tests;

/// <summary>
/// Проверка расчёта статистики тренировочного плана.
/// </summary>
public sealed class StatisticsServiceTests
{
    private readonly StatisticsService _service = new();

    [Fact]
    public void Build_WhenNoTrainings_ReturnsEmptyReportWithColumns()
    {
        var report = _service.Build(Array.Empty<Training>());

        Assert.Equal(0, report.TotalCount);
        Assert.Equal(5, report.ByStatus.Count);
    }

    [Fact]
    public void Build_CountsStatusesAndMinutes()
    {
        var trainings = new[]
        {
            TestData.Strength(),
            TestData.Cardio(),
            TestData.Flexibility()
        };

        var report = _service.Build(trainings);

        Assert.Equal(3, report.TotalCount);
        Assert.Equal(1, report.CompletedCount);
        Assert.Equal(135, report.TotalMinutes);
        Assert.Equal(30, report.CompletedMinutes);
        Assert.Equal(45, report.AverageMinutes);
        Assert.Equal(33.3, report.CompletionPercent);
    }

    [Fact]
    public void Build_CalculatesTonnageOfStrengthTrainings()
    {
        var trainings = new[] { TestData.Strength(), TestData.Cardio() };

        var report = _service.Build(trainings);

        Assert.Equal(1, report.StrengthCount);
        Assert.Equal(3200, report.TotalTonnage);
    }

    [Fact]
    public void Build_GroupsBySportAndIntensity()
    {
        var trainings = new[]
        {
            TestData.Strength(),
            TestData.Strength("Приседания"),
            TestData.Cardio()
        };

        var report = _service.Build(trainings);

        var strengthShare = report.BySport.First(share => share.Sport == SportKind.Strength);
        Assert.Equal(2, strengthShare.Count);
        Assert.Equal(66.7, strengthShare.Percent);
        Assert.Equal(3, report.BySport.Count == 0 ? 0 : report.BySport.Sum(share => share.Count));
        Assert.Equal(3, report.ByIntensity.Sum(share => share.Count));
    }

    [Fact]
    public void Build_HighPriorityCount()
    {
        var trainings = new[] { TestData.Strength(), TestData.Cardio() };

        var report = _service.Build(trainings);

        Assert.Equal(1, report.HighPriorityCount);
    }

    [Fact]
    public void Build_WithPeriod_IncludesBothWholeDaysAndRecalculatesTotals()
    {
        var firstDay = new DateOnly(2026, 6, 12);
        var lastDay = firstDay.AddDays(1);
        var strength = TestData.Strength(status: TrainingStatus.Completed);
        strength.ScheduledDate = firstDay.ToDateTime(TimeOnly.MinValue);
        strength.CompletedAt = lastDay.AddDays(3).ToDateTime(TimeOnly.MinValue);
        var cardio = TestData.Cardio();
        cardio.ScheduledDate = lastDay.ToDateTime(TimeOnly.MaxValue);
        var trainings = new[] { TestData.Strength(), TestData.Flexibility(), strength, cardio };

        var report = _service.Build(trainings, new TrainingDateRange(firstDay, lastDay));

        Assert.Equal(2, report.TotalCount);
        Assert.Equal(105, report.TotalMinutes);
        Assert.Equal(50, report.CompletionPercent);
        Assert.Equal(3200, report.TotalTonnage);
        Assert.Equal(new[] { SportKind.Strength, SportKind.Cardio },
            report.BySport.Select(share => share.Sport).OrderBy(sport => sport));
        Assert.All(report.BySport, share => Assert.Equal(50, share.Percent));
    }

    [Theory]
    [InlineData(12, null, 2)]
    [InlineData(null, 12, 2)]
    [InlineData(null, null, 4)]
    [InlineData(14, null, 0)]
    public void Build_WithOptionalPeriodBounds_FiltersOnlyWhenABoundIsSet(int? start, int? end, int expectedCount)
    {
        var trainings = new[]
        {
            TestData.Strength(), TestData.Cardio(), TestData.Flexibility(),
            TestData.Strength(status: TrainingStatus.Scheduled)
        };
        var period = new TrainingDateRange(
            start.HasValue ? new DateOnly(2026, 6, start.Value) : null,
            end.HasValue ? new DateOnly(2026, 6, end.Value) : null);

        var report = _service.Build(trainings, period);

        Assert.Equal(expectedCount, report.TotalCount);
        Assert.Equal(5, report.ByStatus.Count);
    }

    [Fact]
    public void Build_WithInvertedPeriod_RejectsDateRange()
    {
        var period = new TrainingDateRange(new DateOnly(2026, 6, 13), new DateOnly(2026, 6, 12));

        var exception = Assert.Throws<ArgumentException>(() => _service.Build(Array.Empty<Training>(), period));

        Assert.Equal("period", exception.ParamName);
    }
}
