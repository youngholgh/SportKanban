using Prism.Ioc;
using Prism.Modularity;
using SportKanban.Core.Constants;
using SportKanban.Modules.Board.Views;

namespace SportKanban.Modules.Board;

/// <summary>
/// Модуль Prism «Доска». Регистрирует представление канбан-доски для
/// навигации. Представление открывается командой навигации из оболочки,
/// поэтому модуль не зависит от порядка инициализации других модулей.
/// </summary>
public sealed class BoardModule : IModule
{
    /// <inheritdoc />
    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<BoardView>(ViewNames.Board);
    }

    /// <inheritdoc />
    public void OnInitialized(IContainerProvider containerProvider)
    {
        // Представление доски размещается в регионе основной области
        // по команде навигации, которую выполняет оболочка приложения.
    }
}
