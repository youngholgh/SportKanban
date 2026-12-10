using Prism.Ioc;
using Prism.Modularity;
using SportKanban.Core.Contracts;
using SportKanban.Modules.Workouts.Services;

namespace SportKanban.Modules.Workouts;

/// <summary>
/// Модуль Prism «Тренировки». Регистрирует реализацию сервиса диалоговых
/// окон тренировки, благодаря чему модуль «Доска» получает окна через
/// контейнер зависимостей, не зная об их типах.
/// </summary>
public sealed class TrainingModule : IModule
{
    /// <inheritdoc />
    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterSingleton<ITrainingEditorService, TrainingEditorService>();
    }

    /// <inheritdoc />
    public void OnInitialized(IContainerProvider containerProvider)
    {
        // Модуль не размещает представлений в регионах: его окна открываются
        // по запросу через зарегистрированный сервис.
    }
}
