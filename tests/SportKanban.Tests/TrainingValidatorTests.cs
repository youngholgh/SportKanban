using SportKanban.Core.Models;
using SportKanban.Services;
using Xunit;

namespace SportKanban.Tests;

/// <summary>
/// Проверка правил проверки данных тренировки.
/// </summary>
public sealed class TrainingValidatorTests
{
    private readonly TrainingValidator _validator = new();

    [Fact]
    public void Validate_CorrectTraining_ReturnsNoIssues()
    {
        var result = _validator.Validate(TestData.Strength());

        Assert.True(result.IsValid);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Validate_EmptyTitle_ReturnsTitleIssue()
    {
        var training = TestData.Strength();
        training.Title = "   ";

        var result = _validator.Validate(training);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.PropertyName == nameof(Training.Title));
    }

    [Fact]
    public void Validate_TooLongTitle_ReturnsIssue()
    {
        var training = TestData.Strength();
        training.Title = new string('А', TrainingValidator.MaxTitleLength + 1);

        var result = _validator.Validate(training);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(601)]
    public void Validate_DurationOutOfRange_ReturnsIssue(int minutes)
    {
        var training = TestData.Strength();
        training.DurationMinutes = minutes;

        var result = _validator.Validate(training);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.PropertyName == nameof(Training.DurationMinutes));
    }

    [Fact]
    public void Validate_ScheduledTrainingWithoutDate_ReturnsDateIssue()
    {
        var training = TestData.Strength("Жим лёжа", TrainingStatus.Scheduled);
        training.ScheduledDate = null;

        var result = _validator.Validate(training);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.PropertyName == nameof(Training.ScheduledDate));
    }

    [Fact]
    public void Validate_BacklogTrainingWithoutDate_IsValid()
    {
        var training = TestData.Strength("Жим лёжа", TrainingStatus.Backlog);
        training.ScheduledDate = null;

        var result = _validator.Validate(training);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_StrengthParametersOutOfRange_ReturnsIssue()
    {
        var training = TestData.Strength();
        training.Sets = 0;
        training.Reps = 1000;
        training.WeightKg = 900;

        var result = _validator.Validate(training);

        Assert.False(result.IsValid);
        Assert.Equal(3, result.Issues.Count);
    }

    [Fact]
    public void Validate_Null_ReturnsIssue()
    {
        var result = _validator.Validate(null);

        Assert.False(result.IsValid);
    }
}
