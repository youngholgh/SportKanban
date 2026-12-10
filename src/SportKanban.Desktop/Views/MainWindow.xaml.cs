using System.Windows;

namespace SportKanban.Desktop.Views;

/// <summary>
/// Главное окно приложения. Логика работы с данными находится в модели
/// представления, поэтому в code-behind остаётся только загрузка разметки.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Создание главного окна.</summary>
    public MainWindow()
    {
        InitializeComponent();
    }
}
