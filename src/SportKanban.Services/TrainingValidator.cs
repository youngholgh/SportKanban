using SportKanban.Core.Contracts;
using SportKanban.Core.Models;

namespace SportKanban.Services;

/// <summary>
/// Проверка корректности данных тренировки. Все правила собраны в одном
/// месте и используются как диалогом редактирования, так и прикладным
/// сервисом (принцип DRY).
/// </summary>
public sealed class TrainingValidator : ITrainingValidator
{
    /// <summary>Максимальная длина названия тренировки.</summary>
    public const int MaxTitleLength = 80;

    /// <summary>Максимальная длина описания.</summary>
    public const int MaxDescriptionLength = 1000;

    /// <summary>Максимальная длина заметки.</summary>
    public const int MaxNotesLength = 500;

    /// <summary>Минимальная продолжительность тренировки, минут.</summary>
    public const int MinDurationMinutes = 5;

    /// <summary>Максимальная продолжительность тренировки, минут.</summary>
    public const int MaxDurationMinutes = 600;

    /// <summary>Максимальное количество подходов.</summary>
    public const int MaxSets = 50;

    /// <summary>Максимальное количество повторений.</summary>
    public const int MaxReps = 500;

    /// <summary>Максимальный рабочий вес, килограммов.</summary>
    public const double MaxWeightKg = 500;

    /// <inheritdoc />
    public ValidationResult Validate(Training training)
    {
        if (training == null)
        {
            return new ValidationResult(new[]
            {
                new ValidationIssue(nameof(Training), "Тренировка не задана.")
            });
        }

        var issues = new List<ValidationIssue>();
        ValidateTitle(training, issues);
        ValidateDuration(training, issues);
        ValidateDate(training, issues);
        ValidateText(training, issues);
        ValidateStrength(training, issues);

        return issues.Count == 0 ? ValidationResult.Valid() : new ValidationResult(issues);
    }

    private static void ValidateTitle(Training training, List<ValidationIssue> issues)
    {
        if (string.IsNullOrWhiteSpace(training.Title))
        {
            issues.Add(new ValidationIssue(nameof(Training.Title),
                "Укажите название тренировки."));
            return;
        }

        if (training.Title.Trim().Length > MaxTitleLength)
        {
            issues.Add(new ValidationIssue(nameof(Training.Title),
                $"Название тренировки не должно превышать {MaxTitleLength} символов."));
        }
    }

    private static void ValidateDuration(Training training, List<ValidationIssue> issues)
    {
        if (training.DurationMinutes < MinDurationMinutes)
        {
            issues.Add(new ValidationIssue(nameof(Training.DurationMinutes),
                $"Продолжительность тренировки должна быть не меньше {MinDurationMinutes} минут."));
        }
        else if (training.DurationMinutes > MaxDurationMinutes)
        {
            issues.Add(new ValidationIssue(nameof(Training.DurationMinutes),
                $"Продолжительность тренировки не должна превышать {MaxDurationMinutes} минут."));
        }
    }

    private static void ValidateDate(Training training, List<ValidationIssue> issues)
    {
        var requiresDate = training.Status != TrainingStatus.Backlog;
        if (requiresDate && training.ScheduledDate == null)
        {
            issues.Add(new ValidationIssue(nameof(Training.ScheduledDate),
                "Для колонки «Расписание» и последующих укажите дату тренировки."));
        }

        if (training.ScheduledDate.HasValue)
        {
            var date = training.ScheduledDate.Value.Date;
            if (date < new DateTime(2000, 1, 1))
            {
                issues.Add(new ValidationIssue(nameof(Training.ScheduledDate),
                    "Дата тренировки указана некорректно."));
            }
            else if (date > DateTime.Today.AddYears(5))
            {
                issues.Add(new ValidationIssue(nameof(Training.ScheduledDate),
                    "Дата тренировки слишком далеко в будущем."));
            }
        }
    }

    private static void ValidateText(Training training, List<ValidationIssue> issues)
    {
        if (training.Description != null && training.Description.Length > MaxDescriptionLength)
        {
            issues.Add(new ValidationIssue(nameof(Training.Description),
                $"Описание тренировки не должно превышать {MaxDescriptionLength} символов."));
        }

        if (training.Notes != null && training.Notes.Length > MaxNotesLength)
        {
            issues.Add(new ValidationIssue(nameof(Training.Notes),
                $"Заметка не должна превышать {MaxNotesLength} символов."));
        }
    }

    private static void ValidateStrength(Training training, List<ValidationIssue> issues)
    {
        if (training.Sets.HasValue && (training.Sets.Value < 1 || training.Sets.Value > MaxSets))
        {
            issues.Add(new ValidationIssue(nameof(Training.Sets),
                $"Количество подходов должно быть от 1 до {MaxSets}."));
        }

        if (training.Reps.HasValue && (training.Reps.Value < 1 || training.Reps.Value > MaxReps))
        {
            issues.Add(new ValidationIssue(nameof(Training.Reps),
                $"Количество повторений должно быть от 1 до {MaxReps}."));
        }

        if (training.WeightKg.HasValue &&
            (training.WeightKg.Value < 0 || training.WeightKg.Value > MaxWeightKg))
        {
            issues.Add(new ValidationIssue(nameof(Training.WeightKg),
                $"Рабочий вес должен быть от 0 до {MaxWeightKg} кг."));
        }
    }
}
