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
}
