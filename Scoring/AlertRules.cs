namespace Backend.Scoring;

// Decides whether a change in CURRENT RISK is big enough to alert.
// The cooldown per hub and hazard is checked separately, against saved alerts.
public static class AlertRules
{
    public static bool ShouldAlert(double previousScore, double newScore, double pointThreshold)
    {
        var moved = Math.Abs(RiskBands.Clamp(newScore) - RiskBands.Clamp(previousScore)) >= pointThreshold;
        var changedBand = RiskBands.BandFor(previousScore) != RiskBands.BandFor(newScore);
        return moved || changedBand;
    }
}
