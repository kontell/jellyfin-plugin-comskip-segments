using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Jellyfin.Plugin.ComskipSegments.Configuration;

namespace Jellyfin.Plugin.ComskipSegments.Comskip;

/// <summary>
/// The comskip.ini keys whose value depends on how the plugin runs Comskip, set over whatever
/// ini it is given: a live scan needs <c>live_tv=1</c> and a finished file <c>live_tv=0</c>,
/// every scan needs the <c>.edl</c>, and a live scan's patience with a stalled recording is a
/// plugin setting. Comskip finds a key anywhere in the file, a comment included, and takes
/// the first, so every setting of a key is changed in place, and one the file lacks is added.
/// </summary>
public static class ComskipIni
{
    /// <summary>How long Comskip waits for a growing file each time it finds no more of it (one <c>live_tv_retries</c>).</summary>
    public const int SecondsPerRetry = 4;

    /// <summary>The keys a scan of a finished file runs with.</summary>
    public static IReadOnlyList<(string Key, int Value)> FinishedKeys { get; } = new[]
    {
        ("live_tv", 0), // with 1, Comskip waits live_tv_retries x 4 s at the end of a finished file for more
        ("output_edl", 1),
    };

    /// <summary>The keys a live scan of a recording in progress runs with, from <paramref name="cfg"/>.</summary>
    public static IReadOnlyList<(string Key, int Value)> LiveKeys(PluginConfiguration cfg)
    {
        var keys = new List<(string Key, int Value)>
        {
            ("live_tv", 1),
            ("output_edl", 1),
            ("live_tv_retries", Math.Max(1, cfg.StalledRecordingTimeoutMinutes * 60 / SecondsPerRetry)),
            ("live_tv_follow", 1),
        };
        if (cfg.LiveAnalysisIntervalSeconds > 0)
        {
            keys.Add(("live_master_interval", cfg.LiveAnalysisIntervalSeconds));
        }

        return keys;
    }

    /// <summary><paramref name="text"/> with each of <paramref name="keys"/> set (see class remarks).</summary>
    public static string With(string text, IEnumerable<(string Key, int Value)> keys)
        => keys.Aggregate(text, (t, k) => With(t, k.Key, k.Value));

    /// <summary><paramref name="text"/> with every setting of <paramref name="key"/> changed to <paramref name="value"/>, or the setting added.</summary>
    public static string With(string text, string key, int value)
        => With(text, key, value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary><paramref name="text"/> with each of <paramref name="keys"/> set, values as given (a channel profile's keys).</summary>
    public static string With(string text, IEnumerable<(string Key, string Value)> keys)
        => keys.Aggregate(text, (t, k) => With(t, k.Key, k.Value));

    /// <summary><paramref name="text"/> with every setting of <paramref name="key"/> changed to <paramref name="value"/>, or the setting added.</summary>
    public static string With(string text, string key, string value)
    {
        var setting = Setting(key);
        var line = key + "=" + value;
        return setting.IsMatch(text) ? setting.Replace(text, line.Replace("$", "$$", StringComparison.Ordinal)) : text.TrimEnd() + "\n" + line + "\n";
    }

    /// <summary>
    /// The keys of <paramref name="keys"/> that <paramref name="text"/> sets to another value,
    /// as <c>key=value</c> the way the file has it: what the plugin replaces.
    /// </summary>
    public static IReadOnlyList<string> Replaced(string text, IEnumerable<(string Key, int Value)> keys)
    {
        var replaced = new List<string>();
        foreach (var (key, value) in keys)
        {
            var first = Setting(key).Match(text);
            if (first.Success && first.Groups["value"].Value != value.ToString(System.Globalization.CultureInfo.InvariantCulture))
            {
                replaced.Add(key + "=" + first.Groups["value"].Value);
            }
        }

        return replaced;
    }

    // "live_tv" must not match "live_tv_retries" or "live_tv_follow", nor "my_live_tv".
    private static Regex Setting(string key) =>
        new(@"(?<![A-Za-z_])" + Regex.Escape(key) + @"\s*=\s*(?<value>[^\s;]*)", RegexOptions.CultureInvariant);
}
