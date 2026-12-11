using Jellyfin.Plugin.ComskipSegments.Configuration;
using Jellyfin.Plugin.ComskipSegments.Detection;
using Xunit;

namespace Jellyfin.Plugin.ComskipSegments.Tests;

public class DetectionGateTests
{
    private const string Path = "/media/dvr/Grey's Anatomy/Grey's Anatomy S21E01.ts";

    private static bool Scan(PluginConfiguration cfg, string? channelName = "HBO East", string? channelNumber = "501")
        => DetectionGate.ShouldAutoDetectForInProgressRecording(Path, "Grey's Anatomy", channelName, channelNumber, cfg, out _);

    [Fact]
    public void EmptyListsLetEverythingThrough()
    {
        Assert.True(Scan(new PluginConfiguration(), channelName: null, channelNumber: null));
    }

    [Theory]
    [InlineData("grey's anatomy", true)]  // case is ignored
    [InlineData("Grey*", true)]           // wildcard
    [InlineData("Grey's Anatomy", true)]  // a folder in the path counts too
    [InlineData("Grey", false)]           // no wildcard: the whole name
    public void SeriesAllowList(string entry, bool expected)
    {
        Assert.Equal(expected, Scan(new PluginConfiguration { SeriesAllowList = entry }));
    }

    [Fact]
    public void SeriesBlockListWinsOverAllowList()
    {
        Assert.False(Scan(new PluginConfiguration { SeriesAllowList = "*", SeriesBlockList = "Grey?s*" }));
    }

    [Theory]
    [InlineData("HBO*", "", false)]
    [InlineData("", "501", false)]       // the channel number counts too
    [InlineData("Showtime", "", true)]
    public void ChannelBlockList(string blockName, string blockNumber, bool expected)
    {
        var entries = string.Join('\n', new[] { blockName, blockNumber }.Where(e => e.Length > 0));
        Assert.Equal(expected, Scan(new PluginConfiguration { ChannelBlockList = entries }));
    }

    [Fact]
    public void UnknownChannelFailsClosedForEitherChannelList()
    {
        Assert.False(Scan(new PluginConfiguration { ChannelAllowList = "*" }, channelName: null, channelNumber: null));
        Assert.False(Scan(new PluginConfiguration { ChannelBlockList = "Showtime" }, channelName: null, channelNumber: null));
    }
}
