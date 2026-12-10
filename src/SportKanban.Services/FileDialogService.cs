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
    public string PickDataFileToSave(string title, string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = DataFileFilter,
            DefaultExt = ".json",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = string.IsNullOrWhiteSpace(suggestedFileName)
                ? AppDataPaths.DataFileName
                : suggestedFileName,
            InitialDirectory = GetInitialDirectory()
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private static string GetInitialDirectory() =>
        Directory.Exists(AppDataPaths.DataDirectory) ? AppDataPaths.DataDirectory : null;
}
