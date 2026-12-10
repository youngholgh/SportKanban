namespace SportKanban.Core.Models;

/// <summary>
/// Тренировка — центральная сущность предметной области.
/// Класс модели хранит только данные и простые вычисляемые признаки,
/// не содержит обращений к файлам, интерфейсу и сервисам.
/// </summary>
public sealed class Training
{
    /// <summary>Уникальный идентификатор тренировки.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Название тренировки (обязательное поле).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Описание тренировки: упражнения, порядок выполнения.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Вид спорта.</summary>
    public SportKind Sport { get; set; } = SportKind.Strength;

    /// <summary>Интенсивность нагрузки.</summary>
    public TrainingIntensity Intensity { get; set; } = TrainingIntensity.Medium;

    /// <summary>Приоритет тренировки.</summary>
    public TrainingPriority Priority { get; set; } = TrainingPriority.Medium;

    /// <summary>Колонка канбан-доски, в которой находится тренировка.</summary>
    public TrainingStatus Status { get; set; } = TrainingStatus.Backlog;

    /// <summary>Дата проведения тренировки. Не задана для идей из списка тренировок.</summary>
    public DateTime? ScheduledDate { get; set; }

    /// <summary>Время начала тренировки. Необязательное поле.</summary>
    public TimeSpan? StartTime { get; set; }

    /// <summary>Продолжительность тренировки в минутах.</summary>
    public int DurationMinutes { get; set; } = 60;

    /// <summary>Количество подходов (только для силовой тренировки).</summary>
    public int? Sets { get; set; }

    /// <summary>Количество повторений в подходе (только для силовой тренировки).</summary>
    public int? Reps { get; set; }

    /// <summary>Рабочий вес в килограммах (только для силовой тренировки).</summary>
    public double? WeightKg { get; set; }

    /// <summary>Дополнительные заметки спортсмена.</summary>
    public string Notes { get; set; } = string.Empty;

    /// <summary>Дата и время создания записи.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Дата и время последнего изменения записи.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    /// <summary>Дата и время фактического выполнения тренировки.</summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>Порядковый номер карточки внутри колонки.</summary>
    public int Order { get; set; }

    /// <summary>Признак силовой тренировки: для неё отображаются подходы и повторения.</summary>
    public bool IsStrength => Sport == SportKind.Strength;

    /// <summary>Признак наличия хотя бы одного параметра силовой части.</summary>
    public bool HasStrengthDetails => Sets.HasValue || Reps.HasValue || WeightKg.HasValue;

    /// <summary>
    /// Тоннаж тренировки: подходы, умноженные на повторения и рабочий вес, кг.
    /// Правило хранится в модели, чтобы карточка, отчёт и проверки считали
    /// объём нагрузки одинаково. Для несиловых тренировок и незаполненных
    /// параметров тоннаж равен нулю.
    /// </summary>
    public double Tonnage
    {
        get
        {
            if (!IsStrength)
            {
                return 0;
            }

            var sets = Sets ?? 0;
            var reps = Reps ?? 0;
            var weight = WeightKg ?? 0;
            return sets * reps * weight;
        }
    }

    /// <summary>Создание копии тренировки для редактирования в диалоговом окне.</summary>
    public Training Copy() => (Training)MemberwiseClone();
}
