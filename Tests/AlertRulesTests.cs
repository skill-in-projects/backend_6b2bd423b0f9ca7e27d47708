using Backend.Scoring;

namespace Tests;

public class AlertRulesTests
{
    [Fact]
    public void ShouldAlert_WhenMoveReachesThreshold()
    {
        Assert.True(AlertRules.ShouldAlert(30, 35, 5));
    }

    [Fact]
    public void ShouldNotAlert_WhenMoveIsSmallAndBandIsSame()
    {
        Assert.False(AlertRules.ShouldAlert(30, 34, 5));
    }

    [Fact]
    public void ShouldAlert_WhenBandChangesEvenWithSmallMove()
    {
        Assert.True(AlertRules.ShouldAlert(49, 51, 5));
    }

    [Fact]
    public void ShouldAlert_WhenScoreFallsByThreshold()
    {
        Assert.True(AlertRules.ShouldAlert(35, 29, 5));
    }
}
