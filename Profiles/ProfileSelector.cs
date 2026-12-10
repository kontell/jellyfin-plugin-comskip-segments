using System.Collections.Generic;
using Jellyfin.Plugin.ComskipSegments.Configuration;
using Jellyfin.Plugin.ComskipSegments.Detection;

namespace Jellyfin.Plugin.ComskipSegments.Profiles;

/// <summary>
/// The channel profile a recording runs with, from the channel (and playlist groups) noted for it
/// (<see cref="RecordingChannelCache"/>). Takes nothing from Jellyfin's managers, so the scan and
/// the live coordinator, which sits in the segment provider's graph, can both use it.
/// </summary>
public sealed class ProfileSelector
{
    private readonly RecordingChannelCache _channels;

    public ProfileSelector(RecordingChannelCache channels) => _channels = channels;

    /// <summary>The profile for the recording at <paramref name="mediaPath"/>; null when none applies or its channel is not known.</summary>
    public ChannelProfile? For(string mediaPath)
    {
        var profiles = Plugin.Instance?.Configuration.ChannelProfiles;
        if (profiles is not { Length: > 0 } || !_channels.TryGet(mediaPath, out var channel, out var groups))
        {
            return null;
        }

        return ChannelProfiles.Match(profiles, channel.Name, groups);
    }

    /// <summary>The comskip.ini keys the recording's profile lays over the configured ini (none without a profile).</summary>
    public IReadOnlyList<(string Key, string Value)> KeysFor(string mediaPath)
        => For(mediaPath) is { } profile ? ChannelProfiles.ParseKeys(profile.IniKeys).Keys : System.Array.Empty<(string, string)>();
}
