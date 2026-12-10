using Prism.Ioc;
using Prism.Modularity;
using SportKanban.Core.Constants;
using SportKanban.Modules.Statistics.Views;

namespace SportKanban.Modules.Statistics;

/// <summary>
/// Модуль Prism «Статистика». Регистрирует представление аналитики
/// для навигации в основной области оболочки.
/// </summary>
public sealed class StatisticsModule : IModule
{
    /// <inheritdoc />
    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<StatisticsView>(ViewNames.Statistics);
    }

    /// <inheritdoc />
    public void OnInitialized(IContainerProvider containerProvider)
    {
        // Представление открывается по команде навигации из оболочки.
    }
}
