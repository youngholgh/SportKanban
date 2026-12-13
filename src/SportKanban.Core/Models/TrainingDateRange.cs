namespace SportKanban.Core.Models;

/// <summary>Период по плановым датам тренировок, включая обе границы.</summary>
public readonly record struct TrainingDateRange(DateOnly? From, DateOnly? Through)
{
    public bool HasBounds => From.HasValue || Through.HasValue;

    public bool IsValid => !From.HasValue || !Through.HasValue || From.Value <= Through.Value;

    public bool Includes(DateTime? scheduledDate)
    {
        if (!HasBounds)
        {
            return true;
        }

        if (!scheduledDate.HasValue)
        {
            return false;
        }

        var date = DateOnly.FromDateTime(scheduledDate.Value);
        return (!From.HasValue || date >= From.Value) && (!Through.HasValue || date <= Through.Value);
    }
}
