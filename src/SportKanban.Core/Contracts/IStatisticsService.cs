using SportKanban.Core.Models;

namespace SportKanban.Core.Contracts;

/// <summary>
/// Расчёт аналитических показателей тренировочного плана.
/// Сервис не имеет состояния, поэтому легко проверяется модульными тестами.
/// </summary>
public interface IStatisticsService
{
    /// <summary>Строит отчёт по тренировкам за период или по всему плану.</summary>
    StatisticsReport Build(IReadOnlyCollection<Training> trainings, TrainingDateRange period = default);
}
