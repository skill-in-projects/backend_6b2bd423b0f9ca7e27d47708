using Backend.Scoring;

namespace Tests;

public class RiskBandsTests
{
    [Theory]
    [InlineData(0, "low")]
    [InlineData(24.9, "low")]
    [InlineData(25, "moderate")]
    [InlineData(49.9, "moderate")]
    [InlineData(50, "high")]
    [InlineData(74.9, "high")]
    [InlineData(75, "severe")]
    [InlineData(100, "severe")]
    public void BandFor_UsesFixedCutOffs(double score, string expected)
    {
        Assert.Equal(expected, RiskBands.BandFor(score));
    }

    [Fact]
    public void BandFor_ClampsScoresOutsideZeroToHundred()
    {
        Assert.Equal("low", RiskBands.BandFor(-5));
        Assert.Equal("severe", RiskBands.BandFor(150));
    }

    [Fact]
    public void BandFor_RejectsNaN()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RiskBands.BandFor(double.NaN));
    }
}
