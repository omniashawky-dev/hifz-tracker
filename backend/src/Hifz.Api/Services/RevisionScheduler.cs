using Hifz.Api.Models;

namespace Hifz.Api.Services;

/// <summary>
/// Spaced-repetition ladder for hifz revision. A portion comes back after 1 day, then 3, 7,
/// 14 and 30 days. A good recitation keeps the portion on the same step; a weak one sends it
/// back to the first step.
/// </summary>
public class RevisionScheduler
{
    /// <summary>Intervals in days, indexed by stage.</summary>
    public static readonly int[] IntervalsInDays = { 1, 3, 7, 14, 30 };

    public int MaxStage => IntervalsInDays.Length - 1;

    public (DateOnly DueOn, int Stage) Next(DateOnly from, int currentStage, string grade)
    {
        var stage = currentStage;

        if (grade == Grades.Repeat)
        {
            stage = 0;
        }
        else if (grade == Grades.Excellent)
        {
            stage = Math.Min(currentStage + 1, MaxStage);
        }
        // Grades.Good keeps the current stage.

        return (from.AddDays(IntervalsInDays[stage]), stage);
    }

    /// <summary>A freshly memorised portion starts at the first step, due the next day.</summary>
    public (DateOnly DueOn, int Stage) FirstRevision(DateOnly memorisedOn) =>
        (memorisedOn.AddDays(IntervalsInDays[0]), 0);
}
