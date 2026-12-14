using Jellyfin.Plugin.ComskipSegments.Detection;
using Jellyfin.Plugin.ComskipSegments.Providers;
using Xunit;

namespace Jellyfin.Plugin.ComskipSegments.Tests;

public class ProviderOptOutTests
{
    private static readonly ProviderOptOut.Library Off = new(new[] { "/media/dvr" }, new[] { ComskipSegmentProvider.ProviderName });
    private static readonly ProviderOptOut.Library On = new(new[] { "/media/dvr" }, Array.Empty<string>());

    [Fact]
    public void ARecordingInALibraryThatTurnsTheProviderOffIsLeftAlone()
    {
        Assert.True(ProviderOptOut.IsTurnedOff("/media/dvr/News/News.ts", new[] { Off }));
    }

    [Fact]
    public void TheProviderNameMatchesWhateverItsCase()
    {
        var off = new ProviderOptOut.Library(new[] { "/media/dvr" }, new[] { ComskipSegmentProvider.ProviderName.ToUpperInvariant() });
        Assert.True(ProviderOptOut.IsTurnedOff("/media/dvr/News/News.ts", new[] { off }));
    }

    [Fact]
    public void ALibraryThatKeepsTheProviderIsScanned()
    {
        Assert.False(ProviderOptOut.IsTurnedOff("/media/dvr/News/News.ts", new[] { On }));
    }

    [Fact]
    public void OneLibraryKeepingTheProviderIsEnough()
    {
        var both = new[] { Off, new ProviderOptOut.Library(new[] { "/media" }, Array.Empty<string>()) };
        Assert.False(ProviderOptOut.IsTurnedOff("/media/dvr/News/News.ts", both));
    }

    [Theory]
    [InlineData("/media/dvr2/News/News.ts")]
    [InlineData("/media/other/News.ts")]
    [InlineData(null)]
    public void ARecordingInNoLibraryIsScanned(string? path)
    {
        Assert.False(ProviderOptOut.IsTurnedOff(path, new[] { Off }));
    }

    [Fact]
    public void OtherProvidersTurnedOffDontCount()
    {
        var other = new ProviderOptOut.Library(new[] { "/media/dvr" }, new[] { "Chapter Segments Provider" });
        Assert.False(ProviderOptOut.IsTurnedOff("/media/dvr/News/News.ts", new[] { other }));
    }
}
