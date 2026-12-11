using System.IO;
using Microsoft.Win32;
using SportKanban.Core.Contracts;
using SportKanban.Core.Infrastructure;

namespace SportKanban.Services;

/// <summary>
/// Выбор файлов через стандартные диалоги Windows.
/// </summary>
public sealed class FileDialogService : IFileDialogService
{
    private const string DataFileFilter = "Данные планировщика (*.json)|*.json|Все файлы (*.*)|*.*";
    private const string CsvFileFilter = "Таблица CSV (*.csv)|*.csv";

    /// <inheritdoc />
    public string PickDataFileToOpen(string title)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = DataFileFilter,
            CheckFileExists = true,
            DefaultExt = ".json",
            InitialDirectory = GetInitialDirectory()
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string PickDataFileToSave(string title, string suggestedFileName) =>
        PickFileToSave(title, string.IsNullOrWhiteSpace(suggestedFileName)
            ? AppDataPaths.DataFileName
            : suggestedFileName, DataFileFilter, ".json");

    /// <inheritdoc />
    public string PickCsvFileToSave(string title, string suggestedFileName) =>
        PickFileToSave(title, suggestedFileName, CsvFileFilter, ".csv");

    private static string PickFileToSave(string title, string fileName, string filter, string extension)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            DefaultExt = extension,
            AddExtension = true,
            OverwritePrompt = true,
            FileName = fileName,
            InitialDirectory = GetInitialDirectory()
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private static string GetInitialDirectory() =>
        Directory.Exists(AppDataPaths.DataDirectory) ? AppDataPaths.DataDirectory : null;
}
