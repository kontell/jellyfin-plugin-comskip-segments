using Jellyfin.Plugin.ComskipSegments.Comskip;
using Xunit;

namespace Jellyfin.Plugin.ComskipSegments.Tests;

public class BreakRulerTests
{
    private static CommercialBreak B(double start, double end) => new((long)(start * 1e7), (long)(end * 1e7));

    [Theory]
    [InlineData(29.97, 15.015)]
    [InlineData(59.94, 15.015)]
    [InlineData(23.976, 15.015)]
    [InlineData(25.0, 15.0)]
    [InlineData(null, 15.0)]
    public void UnitRunsSlowForNtscRates(double? fps, double unit)
    {
        Assert.Equal(unit, BreakRuler.Unit(fps));
    }

    [Fact]
    public void CountsBreaksOnTheGridAndLeavesOutTheFileEdges()
    {
        var breaks = new[]
        {
            B(0, 60),        // starts the file: left out
            B(600, 720),     // 120 s: 8 units, also on the 5 s grid
            B(1200, 1237),   // 37 s: off both grids
            B(1800, 1810.2), // 10.2 s: on the 5 s grid only
            B(3000, 3600),   // ends the file: left out
        };

        Assert.Equal(new BreakRuler.Tally(1, 3, 1, 2), BreakRuler.Measure(breaks, 3600, 25));
    }
}
