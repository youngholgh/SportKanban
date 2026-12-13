using System.Globalization;
using System.IO;
using System.Text;
using SportKanban.Core.Contracts;
using SportKanban.Core.Models;

namespace SportKanban.Services;

/// <summary>Записывает статистику в CSV с разделителем «;» и кодировкой UTF-8 с BOM.</summary>
public sealed class StatisticsCsvExporter : IStatisticsCsvExporter
{
    private static readonly CultureInfo NumberCulture = CultureInfo.GetCultureInfo("ru-RU");

    public void Save(string path, StatisticsReport report, TrainingDateRange period)
    {
        ArgumentNullException.ThrowIfNull(report);

        var target = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(target)
            ?? throw new ArgumentException("Укажите имя файла CSV.", nameof(path));
        var temporaryPath = Path.Combine(directory, $".statistics-{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
            {
                WriteReport(writer, report, period);
            }

            File.Move(temporaryPath, target, overwrite: true);
        }
        catch
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Ошибка очистки не должна скрывать причину сбоя экспорта.
            }

            throw;
        }
    }

    private static void WriteReport(TextWriter writer, StatisticsReport report, TrainingDateRange period)
    {
        WriteRow(writer, "Раздел", "Показатель", "Значение", "Доля, %");

        if (!period.HasBounds)
        {
            WriteRow(writer, "Период", "Охват", "Весь план");
        }

        if (period.From is DateOnly start)
        {
            WriteRow(writer, "Период", "Плановая дата с", start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        if (period.Through is DateOnly end)
        {
            WriteRow(writer, "Период", "Плановая дата по", end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        WriteRow(writer, "Сводка", "Всего тренировок", FormatNumber(report.TotalCount));
        WriteRow(writer, "Сводка", "Выполнено", FormatNumber(report.CompletedCount), FormatNumber(report.CompletionPercent));
        WriteRow(writer, "Сводка", "Общая длительность, мин", FormatNumber(report.TotalMinutes));
        WriteRow(writer, "Сводка", "Средняя длительность, мин", FormatNumber(report.AverageMinutes));
        WriteRow(writer, "Сводка", "Силовые тренировки", FormatNumber(report.StrengthCount));
        WriteRow(writer, "Сводка", "Общий тоннаж, кг", FormatNumber(report.TotalTonnage));

        foreach (var share in report.BySport)
        {
            WriteRow(writer, "Вид спорта", share.Title, FormatNumber(share.Count), FormatNumber(share.Percent));
        }

        foreach (var share in report.ByIntensity)
        {
            WriteRow(writer, "Интенсивность", share.Title, FormatNumber(share.Count), FormatNumber(share.Percent));
        }

        foreach (var share in report.ByStatus)
        {
            WriteRow(writer, "Колонка доски", share.Title, FormatNumber(share.Count), FormatNumber(share.Percent));
        }
    }

    private static string FormatNumber(double value) => value.ToString("0.#", NumberCulture);

    private static void WriteRow(TextWriter writer, string section, string metric, string value, string percent = "") =>
        writer.WriteLine(string.Join(';', Escape(section), Escape(metric), Escape(value), Escape(percent)));

    private static string Escape(string value)
    {
        if (value == null)
        {
            return string.Empty;
        }

        return value.Contains(';') || value.Contains('"') || value.Contains('\r') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }
}
