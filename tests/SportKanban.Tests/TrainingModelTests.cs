using SportKanban.Core.Models;
using Xunit;

namespace SportKanban.Tests;

/// <summary>
/// Проверка вычисляемых признаков модели тренировки.
/// </summary>
public sealed class TrainingModelTests
{
    [Fact]
    public void Tonnage_ForStrengthTraining_EqualsSetsTimesRepsTimesWeight()
    {
        var training = TestData.Strength();

        Assert.Equal(3200d, training.Tonnage);
    }

    [Fact]
    public void Tonnage_ForNonStrengthTraining_IsZero()
    {
        var training = TestData.Cardio();

        Assert.Equal(0d, training.Tonnage);
    }

    [Fact]
    public void Tonnage_WhenStrengthParameterIsMissing_TreatsItAsZero()
    {
        var training = TestData.Strength();
        training.Reps = null;

        Assert.Equal(0d, training.Tonnage);
    }

    [Fact]
    public void Tonnage_AfterChangingWeight_FollowsNewValue()
    {
        var training = TestData.Strength();
        training.WeightKg = 100;

        Assert.Equal(4000d, training.Tonnage);
    }

    [Fact]
    public void HasStrengthDetails_WithoutAnyStrengthParameter_IsFalse()
    {
        var training = new Training { Title = "Пустая карточка" };

        Assert.False(training.HasStrengthDetails);
    }
}
