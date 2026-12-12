using System.Windows;

namespace SportKanban.Desktop.Views;

/// <summary>
/// Главное окно приложения. Логика работы с данными находится в модели
/// представления, а здесь обрабатываются команды системной рамки.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Создание главного окна.</summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    private void MinimizeWindow(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void ToggleWindowState(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(this);
        }
        else
        {
            SystemCommands.MaximizeWindow(this);
        }
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);
}
