using System.Windows;

namespace SportKanban.Modules.Workouts.Views;

/// <summary>
/// Окно создания и редактирования тренировки.
/// Логика размещена в модели представления, в code-behind выполняется
/// только загрузка XAML-разметки.
/// </summary>
public partial class TrainingEditorWindow : Window
{
    /// <summary>Создание окна.</summary>
    public TrainingEditorWindow()
    {
        InitializeComponent();
    }
}
