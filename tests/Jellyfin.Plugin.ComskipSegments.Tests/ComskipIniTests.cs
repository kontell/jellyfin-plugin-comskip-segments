using Jellyfin.Plugin.ComskipSegments.Comskip;
using Jellyfin.Plugin.ComskipSegments.Configuration;
using Xunit;

namespace Jellyfin.Plugin.ComskipSegments.Tests;

public class ComskipIniTests
{
    [Fact]
    public void ChangesEverySettingOfAKeyCommentsIncluded()
    {
        Assert.Equal(
            "output_edl=1 ; comment live_tv=0\nlive_tv=0\n",
            ComskipIni.With("output_edl=0 ; comment live_tv=1\nlive_tv = 1\n", ComskipIni.FinishedKeys));
    }

    [Fact]
    public void LeavesKeysThatOnlyStartTheSameAlone()
    {
        Assert.Equal(
            "live_tv=0\nlive_tv_retries=16\nlive_tv_follow=1\nmy_live_tv=1\n",
            ComskipIni.With("live_tv=1\nlive_tv_retries=16\nlive_tv_follow=1\nmy_live_tv=1\n", "live_tv", 0));
    }

    [Fact]
    public void AddsAKeyTheFileLacks()
    {
        Assert.Equal("detect_method=43\noutput_edl=1\n", ComskipIni.With("detect_method=43\n\n", "output_edl", 1));
    }

    [Fact]
    public void AnIniThatAlreadyHasTheKeysIsUnchanged()
    {
        const string ini = "detect_method=43\nlive_tv=0\t\t; live\noutput_edl=1\n";
        Assert.Equal(ini, ComskipIni.With(ini, ComskipIni.FinishedKeys));
    }

    [Fact]
    public void LiveKeysComeFromTheSettings()
    {
        var keys = ComskipIni.LiveKeys(new PluginConfiguration { StalledRecordingTimeoutMinutes = 20, LiveAnalysisIntervalSeconds = 60 });
        Assert.Equal(
            new[] { ("live_tv", 1), ("output_edl", 1), ("live_tv_retries", 300), ("live_tv_follow", 1), ("live_master_interval", 60) },
            keys);
    }

    [Fact]
    public void NoPeriodicAnalysisKeyWhenItIsOff()
    {
        var keys = ComskipIni.LiveKeys(new PluginConfiguration { StalledRecordingTimeoutMinutes = 0, LiveAnalysisIntervalSeconds = 0 });
        Assert.DoesNotContain(keys, k => k.Key == "live_master_interval");
        Assert.Contains(("live_tv_retries", 1), keys);
    }

    [Fact]
    public void ReplacedNamesWhatTheFileSetsOtherwise()
    {
        var ini = "live_tv=1\nlive_tv_retries=16\noutput_edl=1\n";
        Assert.Equal(new[] { "live_tv=1" }, ComskipIni.Replaced(ini, ComskipIni.FinishedKeys));
        Assert.Equal(
            new[] { "live_tv_retries=16" },
            ComskipIni.Replaced(ini, ComskipIni.LiveKeys(new PluginConfiguration { StalledRecordingTimeoutMinutes = 20, LiveAnalysisIntervalSeconds = 0 })));
    }
}
