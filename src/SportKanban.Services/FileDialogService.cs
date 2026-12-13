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
    private const string DatabaseFilter = "База SportKanban (*.db)|*.db";
    private const string JsonFilter = "План JSON (*.json)|*.json";
    private const string CsvFileFilter = "Таблица CSV (*.csv)|*.csv";

    /// <inheritdoc />
    public string PickDataFileToOpen(string title)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = "Планы SportKanban (*.db;*.json)|*.db;*.json|" + DatabaseFilter + "|" + JsonFilter,
            CheckFileExists = true,
            DefaultExt = ".db",
            InitialDirectory = GetInitialDirectory()
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string PickDataFileToSave(string title, string suggestedFileName, bool databaseOnly = false) =>
        PickFileToSave(title, string.IsNullOrWhiteSpace(suggestedFileName)
            ? Path.GetFileNameWithoutExtension(AppDataPaths.DatabaseFileName)
            : suggestedFileName, databaseOnly ? DatabaseFilter : DatabaseFilter + "|" + JsonFilter, ".db",
            overwritePrompt: !databaseOnly);

    /// <inheritdoc />
    public string PickCsvFileToSave(string title, string suggestedFileName) =>
        PickFileToSave(title, suggestedFileName, CsvFileFilter, ".csv");

    private static string PickFileToSave(
        string title, string fileName, string filter, string extension, bool overwritePrompt = true)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            DefaultExt = extension,
            AddExtension = true,
            OverwritePrompt = overwritePrompt,
            FileName = fileName,
            InitialDirectory = GetInitialDirectory()
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private static string GetInitialDirectory() =>
        Directory.Exists(AppDataPaths.DataDirectory) ? AppDataPaths.DataDirectory : null;
}
