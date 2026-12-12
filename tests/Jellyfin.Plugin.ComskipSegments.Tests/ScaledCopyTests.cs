using Jellyfin.Plugin.ComskipSegments.Comskip;
using Jellyfin.Plugin.ComskipSegments.Configuration;
using Xunit;

namespace Jellyfin.Plugin.ComskipSegments.Tests;

public class ScaledCopyTests
{
    [Theory]
    [InlineData(720, 2160, false, true)]   // UHD
    [InlineData(720, 1080, false, false)]  // HD: analysed as it is
    [InlineData(480, 1440, false, true)]   // taller than HD
    [InlineData(720, 576, false, false)]
    [InlineData(720, 1080, true, true)]    // HDR: tone mapped
    [InlineData(720, 720, true, true)]
    [InlineData(0, 2160, true, false)]     // as recorded
    [InlineData(720, null, false, false)]  // no video found
    public void WantsACopyOfUhdOrHdrRecordings(int height, int? videoHeight, bool hdr, bool expected)
    {
        Assert.Equal(expected, ScaledCopy.Wants(height, videoHeight, hdr));
    }

    [Theory]
    [InlineData(1200.0, 1200.0, true)]
    [InlineData(1200.0, 1191.0, true)]
    [InlineData(1200.0, 1189.0, false)]
    [InlineData(1200.0, null, false)]
    [InlineData(null, 1200.0, false)]
    public void ACopyCoversTheRecordingToWithinTenSeconds(double? recording, double? copy, bool expected)
    {
        Assert.Equal(expected, ScaledCopy.Covers(recording, copy));
    }

    [Fact]
    public void InputOptionsGoInFrontOfTheRecordingNotTheDeviceSetup()
    {
        Assert.Equal(
            "-init_hw_device vaapi=va:/dev/dri/renderD128 -hwaccel vaapi -follow 1 -rw_timeout 5 -i file:\"/dvr/a -i b.ts\"",
            ScaledCopy.WithInputOptions("-init_hw_device vaapi=va:/dev/dri/renderD128 -hwaccel vaapi -i file:\"/dvr/a -i b.ts\"", "-follow 1 -rw_timeout 5")
                .Replace("  ", " ", StringComparison.Ordinal));
    }

    [Fact]
    public void InputOptionsAloneBeforeABareInput()
    {
        Assert.Equal("-follow 1 -i file:\"/dvr/a.ts\"", ScaledCopy.WithInputOptions("-i file:\"/dvr/a.ts\"", "-follow 1"));
    }

    [Fact]
    public void TheCopyKeepsTheRecordingsFileName()
    {
        Assert.Equal(Path.Combine("/work", ScaledCopy.FolderName, "News 2026.ts"), ScaledCopy.CopyPath("/work", "/dvr/News/News 2026.ts"));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(720, 720)]
    [InlineData(100, 240)]
    [InlineData(4000, 1080)]
    public void HeightIsAsRecordedOrWithinRange(int setting, int expected)
    {
        Assert.Equal(expected, ScaledCopy.Height(new PluginConfiguration { AnalysisHeight = setting }));
    }
}
