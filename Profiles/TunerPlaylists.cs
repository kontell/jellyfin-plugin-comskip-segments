using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Net;
using MediaBrowser.Model.LiveTv;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ComskipSegments.Profiles;

/// <summary>
/// A channel's groups in the playlists of Jellyfin's M3U tuners, for the channel profiles that
/// go by group: its <c>group-title</c> split at semicolons, as Kodi's IPTV Simple client reads
/// it. A read of the playlists is kept for five minutes. URLs carry account tokens and are
/// never logged.
/// </summary>
public sealed class TunerPlaylists
{
    private static readonly TimeSpan Keep = TimeSpan.FromMinutes(5);
    private static readonly Regex Attribute = new("([A-Za-z0-9_-]+)=\"([^\"]*)\"", RegexOptions.Compiled);
    private static readonly Regex Url = new(@"[a-z]+://\S+", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly IConfigurationManager _config;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<TunerPlaylists> _logger;
    private readonly SemaphoreSlim _reads = new(1, 1);
    private (DateTime AtUtc, IReadOnlyList<Entry> Entries)? _last;

    public TunerPlaylists(IConfigurationManager config, IHttpClientFactory http, ILogger<TunerPlaylists> logger)
    {
        _config = config;
        _http = http;
        _logger = logger;
    }

    /// <summary>A channel of a playlist, named as Jellyfin's M3U tuner names it.</summary>
    public sealed record Entry(string Name, string? GroupTitle)
    {
        /// <summary>Gets the channel's groups: its group-title split at semicolons.</summary>
        public IReadOnlyList<string> Groups => (GroupTitle ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>The groups of the channel named <paramref name="channelName"/> in the first playlist that has it; null when no playlist could be read that has it.</summary>
    public async Task<IReadOnlyList<string>?> GroupsAsync(string? channelName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(channelName))
        {
            return null;
        }

        var entries = await ReadAsync(cancellationToken).ConfigureAwait(false);
        return entries.FirstOrDefault(e => string.Equals(e.Name, channelName.Trim(), StringComparison.OrdinalIgnoreCase))?.Groups;
    }

    private async Task<IReadOnlyList<Entry>> ReadAsync(CancellationToken cancellationToken)
    {
        await _reads.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_last is { } last && DateTime.UtcNow - last.AtUtc < Keep)
            {
                return last.Entries;
            }

            var tuners = _config.GetConfiguration<LiveTvOptions>("livetv").TunerHosts
                .Where(t => string.Equals(t.Type, "m3u", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(t.Url))
                .ToList();
            var entries = new List<Entry>();
            var failed = false;
            foreach (var tuner in tuners)
            {
                try
                {
                    string text;
                    if (!tuner.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    {
                        text = await File.ReadAllTextAsync(tuner.Url, cancellationToken).ConfigureAwait(false);
                    }
                    else if (Uri.TryCreate(tuner.Url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                    {
                        text = await _http.CreateClient(NamedClient.Default).GetStringAsync(uri, cancellationToken).ConfigureAwait(false);
                    }
                    else
                    {
                        throw new UriFormatException("the tuner's URL is neither http nor https");
                    }

                    entries.AddRange(Parse(text));
                }
                catch (Exception ex) when (ex is IOException or HttpRequestException or UnauthorizedAccessException or UriFormatException or NotSupportedException or ArgumentException
                    || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
                {
                    failed = true;
                    _logger.LogWarning("Could not read the playlist of tuner {Tuner} for channel groups: {Problem}", tuner.FriendlyName ?? tuner.Id, Url.Replace(ex.Message, "<url>"));
                }
            }

            // A tuner that could not be read is asked again next time.
            _last = failed ? null : (DateTime.UtcNow, entries);
            return entries;
        }
        finally
        {
            _reads.Release();
        }
    }

    /// <summary>The channels of an M3U playlist, in order.</summary>
    internal static IReadOnlyList<Entry> Parse(string text)
    {
        var entries = new List<Entry>();
        string? extInf = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("#EXTINF", StringComparison.OrdinalIgnoreCase))
            {
                extInf = line;
                continue;
            }

            if (line.StartsWith('#') || extInf is null)
            {
                continue;
            }

            var attributes = Attribute.Matches(extInf).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value, StringComparer.OrdinalIgnoreCase);
            if (ChannelName(extInf, attributes) is { } name)
            {
                entries.Add(new Entry(name, attributes.GetValueOrDefault("group-title")));
            }

            extInf = null;
        }

        return entries;
    }

    /// <summary>
    /// Jellyfin's rule (M3uParser.GetChannelName), so the name matches what its clients show: the
    /// text after the last comma of the line, less a leading "84." style number; else tvg-name,
    /// else tvg-id.
    /// </summary>
    private static string? ChannelName(string extInf, IReadOnlyDictionary<string, string> attributes)
    {
        var parts = extInf.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var name = parts.Length > 1 ? parts[^1].Trim() : null;
        var space = name?.IndexOf(' ', StringComparison.Ordinal) ?? -1;
        if (name is not null && space > 0
            && double.TryParse(name.AsSpan(0, space).Trim(" .".AsSpan()), NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            name = name[(space + 1)..].Trim();
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            name = attributes.GetValueOrDefault("tvg-name");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            name = attributes.GetValueOrDefault("tvg-id");
        }

        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }
}
