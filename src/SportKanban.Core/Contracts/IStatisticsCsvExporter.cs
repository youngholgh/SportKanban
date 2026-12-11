using SportKanban.Core.Models;

namespace SportKanban.Core.Contracts;

/// <summary>Сохраняет сводку и распределения отчёта в CSV.</summary>
public interface IStatisticsCsvExporter
{
    void Save(string path, StatisticsReport report, TrainingDateRange period);
}
