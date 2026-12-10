using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jellyfin.Plugin.ComskipSegments.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Model.LiveTv;

namespace Jellyfin.Plugin.ComskipSegments;

/// <summary>
/// The folders whose videos count as DVR recordings: the "Recordings folders" setting (one
/// per line), or, when it is empty, the folders Jellyfin's own DVR records into (Live TV
/// settings: the recording path, or Jellyfin's default when that is empty, plus the
/// separate movie and series paths). Every folder includes everything below it.
/// </summary>
public static class RecordingRoots
{
    /// <summary>Gets or sets Jellyfin's configuration, set by the plugin on start.</summary>
    public static IConfigurationManager? Config { get; set; }

    /// <summary>The folders typed into the setting, one per line.</summary>
    public static IReadOnlyList<string> Configured(PluginConfiguration cfg) =>
        Split(cfg.RecordingsPath);

    /// <summary>The folders Jellyfin's own DVR records into; empty when they can't be read.</summary>
    public static IReadOnlyList<string> FromJellyfin()
    {
        var config = Config;
        if (config is null)
        {
            return Array.Empty<string>();
        }

        try
        {
            if (config.GetConfiguration("livetv") is not LiveTvOptions o)
            {
                return Array.Empty<string>();
            }

            // As Jellyfin's RecordingsManager.DefaultRecordingPath does.
            var main = string.IsNullOrWhiteSpace(o.RecordingPath)
                ? Path.Combine(config.CommonApplicationPaths.DataPath, "livetv", "recordings")
                : o.RecordingPath;
            return Distinct(new[] { main, o.MovieRecordingPath, o.SeriesRecordingPath });
        }
        catch (Exception)
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>The folders in use: the setting's, or Jellyfin's DVR folders when the setting is empty.</summary>
    public static IReadOnlyList<string> Effective(PluginConfiguration cfg)
    {
        var configured = Configured(cfg);
        return configured.Count > 0 ? configured : FromJellyfin();
    }

    /// <summary>True if <paramref name="path"/> is in one of the recording folders in use (or below one).</summary>
    public static bool Contains(PluginConfiguration cfg, string? path) => IsUnderAny(path, Effective(cfg));

    /// <summary>True if <paramref name="path"/> is in one of <paramref name="roots"/> or below one.</summary>
    public static bool IsUnderAny(string? path, IEnumerable<string> roots)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception)
        {
            return false;
        }

        foreach (var root in roots)
        {
            string rootFull;
            try
            {
                rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            }
            catch (Exception)
            {
                continue;
            }

            if (full.StartsWith(rootFull, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Non-empty, trimmed lines of a multi-line setting, each once.</summary>
    public static IReadOnlyList<string> Split(string? text) =>
        Distinct((text ?? string.Empty).Split('\n'));

    private static IReadOnlyList<string> Distinct(IEnumerable<string?> paths) =>
        paths
            .Select(p => p?.Trim() ?? string.Empty)
            .Where(p => p.Length > 0)
            .Select(p => p.Length > 1 ? p.TrimEnd('/', '\\') : p)
            .Distinct(StringComparer.Ordinal)
            .ToList();
}
