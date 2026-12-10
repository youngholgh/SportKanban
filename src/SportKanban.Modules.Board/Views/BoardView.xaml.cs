using System.Windows.Controls;

namespace SportKanban.Modules.Board.Views;

/// <summary>
/// Представление канбан-доски тренировок.
/// Вся логика находится в модели представления, поэтому в code-behind
/// остаётся только инициализация компонентов XAML.
/// </summary>
public partial class BoardView : UserControl
{
    /// <summary>Создание представления.</summary>
    public BoardView()
    {
        InitializeComponent();
    }
}
