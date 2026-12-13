using Jellyfin.Plugin.ComskipSegments.Comskip;
using Jellyfin.Plugin.ComskipSegments.Detection;
using Xunit;

namespace Jellyfin.Plugin.ComskipSegments.Tests;

public class LiveSegmentPublisherTests
{
    private const long Tolerance = TimeSpan.TicksPerSecond / 2;

    private static CommercialBreak Break(double start, double end)
        => new((long)(start * TimeSpan.TicksPerSecond), (long)(end * TimeSpan.TicksPerSecond));

    [Fact]
    public void BreaksMovedByAFrameAreTheSame()
    {
        Assert.True(LiveSegmentPublisher.SameBreaks(
            new[] { Break(262.4, 383.9), Break(1030.8, 1226.8) },
            new[] { Break(262.44, 383.87), Break(1030.76, 1226.83) },
            Tolerance));
    }

    [Fact]
    public void AnEndThatMovedFurtherIsAChange()
    {
        Assert.False(LiveSegmentPublisher.SameBreaks(new[] { Break(262.4, 383.9) }, new[] { Break(262.4, 390.0) }, Tolerance));
    }

    [Fact]
    public void ABreakMoreOrLessIsAChange()
    {
        Assert.False(LiveSegmentPublisher.SameBreaks(new[] { Break(262.4, 383.9) }, new[] { Break(262.4, 383.9), Break(1030.8, 1226.8) }, Tolerance));
    }

    [Fact]
    public void NothingPublishedYetIsAChange()
    {
        Assert.False(LiveSegmentPublisher.SameBreaks(null, new[] { Break(262.4, 383.9) }, Tolerance));
        Assert.True(LiveSegmentPublisher.SameBreaks(Array.Empty<CommercialBreak>(), Array.Empty<CommercialBreak>(), Tolerance));
    }
}
