namespace Backend.Scoring;

// Fixed cut-offs for 0-100 scores. They do not depend on which hubs exist.
// Proposed values, waiting for approval: low below 25, moderate 25 to under 50, high 50 to under 75, severe 75 and up.
public static class RiskBands
{
    public const double ModerateFrom = 25;
    public const double HighFrom = 50;
    public const double SevereFrom = 75;

    public static double Clamp(double score)
    {
        if (double.IsNaN(score))
        {
            throw new ArgumentOutOfRangeException(nameof(score), "A risk score cannot be NaN.");
        }
        return Math.Clamp(score, 0, 100);
    }

    public static string BandFor(double score)
    {
        var clamped = Clamp(score);
        if (clamped >= SevereFrom) return "severe";
        if (clamped >= HighFrom) return "high";
        if (clamped >= ModerateFrom) return "moderate";
        return "low";
    }
}
