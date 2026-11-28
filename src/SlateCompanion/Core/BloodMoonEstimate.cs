namespace SlateCompanion;

/// <summary>
/// Rough estimate of when the next Blood Moon may be scheduled, from the save's elapsed Blood Moon timer. The timer
/// counts up in time-of-day units (360 = one in-game day); past 2520 the game schedules a Blood Moon for a midnight,
/// which inhibitors can defer. The result is an estimate, not an exact countdown.
/// </summary>
public static class BloodMoonEstimate
{
    public const double SchedulingThreshold = 2520.0;  // 7 in-game days ≈ 2h48m of active play
    public const double SecondsPerUnit = 4.0;          // 1 unit ≈ 4 in-game minutes ≈ 4 real seconds

    /// <summary>Rejects NaN, infinite and negative values; any valid value at or past the threshold has zero left.</summary>
    public static bool TryRemaining(double timer, out TimeSpan remaining)
    {
        if (double.IsNaN(timer) || double.IsInfinity(timer) || timer < 0)
        {
            remaining = default;
            return false;
        }
        remaining = TimeSpan.FromSeconds(Math.Max(0, (SchedulingThreshold - timer) * SecondsPerUnit));
        return true;
    }

    /// <summary>h:mm:ss with two-digit minutes and seconds (hours are not padded).</summary>
    public static string Format(TimeSpan remaining) =>
        $"{(int)remaining.TotalHours}:{remaining.Minutes:00}:{remaining.Seconds:00}";
}
