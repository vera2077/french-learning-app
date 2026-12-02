using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Performance-based spacing for review items.
///
/// <para>Only a clean first-attempt pass is a "fresh success": it raises confidence and
/// repetitions and schedules the next review at 1, 3, 6, 12, 24, 48 days, then continues
/// with a capped 1.5x growth. A failure or a pass after retry resets repetitions and the
/// interval to zero and brings the item back immediately; neither increases confidence or
/// counts toward maturity.</para>
///
/// <para>Maturity is represented by <c>Repetitions &gt;= 3 &amp;&amp; Confidence &gt;= 4</c>.
/// Repetitions are bounded by <see cref="MaxRepetitions"/>, so interval calculation is
/// constant time at the cap. All timestamps returned by <see cref="Apply"/> are in UTC.</para>
/// </summary>
public sealed class ReviewScheduler : IReviewScheduler
{
    private static readonly int[] IntervalsDays = { 1, 3, 6, 12, 24, 48 };
    private const int MaxConfidence = 5;
    private const int MaxIntervalDays = 365;

    /// <summary>
    /// Finite bound on persisted/loaded review repetitions. The interval ladder is
    /// 1, 3, 6, 12, 24, 48 days, then grows by ~1.5x until it saturates at 365 days by
    /// repetition 11. A cap of 12 (one step past saturation) keeps scheduling semantics
    /// intact while making iteration bounded even for hostile stored values.
    /// </summary>
    public const int MaxRepetitions = 12;

    public static bool IsMature(ItemProgressRecord progress) =>
        progress.Repetitions >= 3 && progress.Confidence >= 4;

    // Forward the interface call to the existing static rule. Explicit implementation
    // keeps the pre-existing static helper available to callers.
    bool IReviewScheduler.IsMature(ItemProgressRecord progress) => IsMature(progress);

    public ItemProgressRecord Apply(ItemProgressRecord? current, Skill skill, ReviewOutcome outcome, DateTime now)
    {
        var utcNow = ToUtc(now);
        int confidence = Math.Clamp(current?.Confidence ?? 0, 0, MaxConfidence);
        var currentRepetitions = ClampRepetitions(current?.Repetitions ?? 0);
        int repetitions;
        int intervalDays;
        DateTime dueAt;

        switch (outcome)
        {
            case ReviewOutcome.PassedFirstAttempt:
                confidence = Math.Min(MaxConfidence, confidence + 1);
                repetitions = Math.Min(MaxRepetitions, currentRepetitions + 1);
                intervalDays = NextInterval(repetitions);
                dueAt = utcNow.AddDays(intervalDays);
                break;

            case ReviewOutcome.Failed:
                // A miss is not progress: step confidence back, reset spacing, retry now.
                confidence = Math.Max(0, confidence - 1);
                repetitions = 0;
                intervalDays = 0;
                dueAt = utcNow;
                break;

            case ReviewOutcome.PassedAfterRetry:
                // Eventual success is not a fresh success: no confidence/repetition gain.
                repetitions = 0;
                intervalDays = 0;
                dueAt = utcNow;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown review outcome.");
        }

        return new ItemProgressRecord(
            current?.ItemId ?? string.Empty,
            skill,
            confidence,
            repetitions,
            intervalDays,
            dueAt,
            utcNow);
    }

    private static int ClampRepetitions(int repetitions) => Math.Clamp(repetitions, 0, MaxRepetitions);

    private static int NextInterval(int repetitions)
    {
        var bounded = ClampRepetitions(repetitions);
        if (bounded <= IntervalsDays.Length)
            return IntervalsDays[bounded - 1];

        // Constant time at the cap; the ladder is already saturated at 365 days there.
        if (bounded >= MaxRepetitions)
            return MaxIntervalDays;

        // Continue reasonably past the table: grow by ~1.5x, capped at one year.
        var extended = IntervalsDays[^1];
        for (var i = IntervalsDays.Length; i < bounded; i++)
            extended = Math.Min(MaxIntervalDays, (int)Math.Round(extended * 1.5));
        return extended;
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
