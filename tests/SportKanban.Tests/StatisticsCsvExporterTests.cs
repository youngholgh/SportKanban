using System.IO;
using SportKanban.Core.Models;
using SportKanban.Services;
using Xunit;

namespace SportKanban.Tests;

public sealed class StatisticsCsvExporterTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("SportKanban-csv-").FullName;
    private readonly StatisticsCsvExporter _exporter = new();

    private string ReportPath => Path.Combine(_directory, "statistics.csv");

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Save_ExportsFilteredStatisticsInUtf8WithRussianDecimalSeparator()
    {
        var period = new TrainingDateRange(new DateOnly(2026, 6, 10), new DateOnly(2026, 6, 12));
        var trainings = new[]
        {
            TestData.Strength(status: TrainingStatus.Scheduled),
            TestData.Strength("Приседания", TrainingStatus.Scheduled),
            TestData.Flexibility(), TestData.Cardio(), TestData.Strength()
        };
        var report = new StatisticsService().Build(trainings, period);

        _exporter.Save(ReportPath, report, period);

        var bytes = File.ReadAllBytes(ReportPath);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
        var rows = File.ReadAllLines(ReportPath);
        Assert.Equal("Раздел;Показатель;Значение;Доля, %", rows[0]);
        Assert.Contains("Период;Плановая дата с;2026-06-10;", rows);
        Assert.Contains("Период;Плановая дата по;2026-06-12;", rows);
        Assert.Contains("Сводка;Всего тренировок;3;", rows);
        Assert.Contains("Сводка;Выполнено;1;33,3", rows);
        Assert.Contains("Вид спорта;Силовая;2;66,7", rows);
        Assert.Contains("Интенсивность;Высокая;2;66,7", rows);
        Assert.Contains("Колонка доски;Расписание;2;66,7", rows);
        Assert.DoesNotContain(rows, row => row.StartsWith("Вид спорта;Кардио;"));
    }

    [Fact]
    public void Save_QuotesFieldsContainingSeparatorsQuotesAndLineBreaks()
    {
        var report = new StatisticsReport
        {
            BySport = new[] { new SportShare { Title = "Силовая; \"зал\"\nгруппа", Count = 1, Percent = 100 } }
        };

        _exporter.Save(ReportPath, report, default);

        var csv = File.ReadAllText(ReportPath);
        Assert.Contains("Вид спорта;\"Силовая; \"\"зал\"\"\nгруппа\";1;100", csv);
    }

    [Fact]
    public void Save_ReplacesPreviousFileWithoutLeavingTemporaryFiles()
    {
        File.WriteAllText(ReportPath, "Старый отчёт");

        _exporter.Save(ReportPath, StatisticsReport.Empty, default);

        var rows = File.ReadAllLines(ReportPath);
        Assert.DoesNotContain("Старый отчёт", rows);
        Assert.Contains("Период;Охват;Весь план;", rows);
        Assert.Equal(ReportPath, Assert.Single(Directory.GetFiles(_directory)));
    }

    [Fact]
    public void Save_WhenTargetIsLocked_KeepsExistingFileAndCleansUpTemporaryFile()
    {
        File.WriteAllText(ReportPath, "Старый отчёт");

        using (File.Open(ReportPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var failure = Record.Exception(() => _exporter.Save(ReportPath, StatisticsReport.Empty, default));
            Assert.True(failure is IOException or UnauthorizedAccessException, failure?.ToString());
        }

        Assert.Equal("Старый отчёт", File.ReadAllText(ReportPath));
        Assert.Equal(ReportPath, Assert.Single(Directory.GetFiles(_directory)));
    }
}
