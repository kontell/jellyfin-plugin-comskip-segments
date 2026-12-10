namespace Jellyfin.Plugin.ComskipSegments.Configuration;

/// <summary>
/// Settings for the recordings of some channels: one channel, or several that behave alike.
/// The first profile whose channels or playlist groups match a recording's channel applies;
/// a recording no profile matches, or whose channel is not known, runs with the general
/// settings. See <see cref="Profiles.ChannelProfiles"/>.
/// </summary>
public class ChannelProfile
{
    /// <summary>Gets or sets the profile's name, for the settings page and the log.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the channel names, as Jellyfin shows them, separated by semicolons or lines.
    /// Case and accents are ignored, and * stands for any text.
    /// </summary>
    public string Channels { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the groups of the M3U tuner's playlist, matched as channel names are. A
    /// channel's groups are its group-title split at semicolons.
    /// </summary>
    public string Groups { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets comskip.ini keys for these channels, key=value separated by semicolons or
    /// lines, laid over the configured ini. The run-mode keys the plugin sets win.
    /// </summary>
    public string IniKeys { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether these channels' recordings are scanned while they record (when live scanning is on at all).</summary>
    public bool LiveScan { get; set; } = true;
}
