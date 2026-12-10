using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Jellyfin.Plugin.ComskipSegments.Comskip;
using Jellyfin.Plugin.ComskipSegments.Configuration;

namespace Jellyfin.Plugin.ComskipSegments.Profiles;

/// <summary>Which channel profile a recording runs with, and the comskip.ini keys it lays over the configured ini.</summary>
public static class ChannelProfiles
{
    private static readonly Regex Key = new("^[a-z0-9_]+$", RegexOptions.Compiled);

    /// <summary>The keys the plugin sets for its runs itself (<see cref="ComskipIni"/>): a profile's value for one of them is left out.</summary>
    public static readonly IReadOnlySet<string> PluginKeys = new HashSet<string>(
        ComskipIni.FinishedKeys.Select(k => k.Key)
            .Concat(ComskipIni.LiveKeys(new PluginConfiguration { LiveAnalysisIntervalSeconds = 60 }).Select(k => k.Key)),
        StringComparer.Ordinal);

    /// <summary>The first profile that lists the channel, or one of its playlist groups; null when none does or the channel is not known.</summary>
    public static ChannelProfile? Match(IEnumerable<ChannelProfile>? profiles, string? channelName, IReadOnlyList<string>? channelGroups)
    {
        if (string.IsNullOrWhiteSpace(channelName))
        {
            return null;
        }

        var groups = channelGroups ?? Array.Empty<string>();
        return (profiles ?? Array.Empty<ChannelProfile>()).FirstOrDefault(p => p is not null
            && (Patterns(p.Channels).Any(pattern => Matches(pattern, channelName))
                || Patterns(p.Groups).Any(pattern => groups.Any(g => Matches(pattern, g)))));
    }

    /// <summary>
    /// Whether a channel or group name fits a pattern: case and accents are ignored, so "Télé One"
    /// fits a channel the playlist calls "Tele One", and * stands for any text.
    /// </summary>
    public static bool Matches(string pattern, string name)
    {
        var regex = "^" + string.Join(".*", Fold(pattern).Split('*').Select(Regex.Escape)) + "$";
        return Regex.IsMatch(Fold(name), regex, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    }

    /// <summary>A profile's channel or group patterns: separated by semicolons or lines, blanks dropped.</summary>
    public static IReadOnlyList<string> Patterns(string? list)
        => (list ?? string.Empty).Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>
    /// A profile's ini keys: key=value pairs separated by semicolons or lines, a line starting
    /// with # a comment. A key the plugin sets itself, or a pair it cannot read, is left out and
    /// said why.
    /// </summary>
    public static (IReadOnlyList<(string Key, string Value)> Keys, IReadOnlyList<string> Problems) ParseKeys(string? text)
    {
        var keys = new List<(string Key, string Value)>();
        var problems = new List<string>();
        foreach (var part in (text ?? string.Empty).Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (part.StartsWith('#'))
            {
                continue;
            }

            var eq = part.IndexOf('=', StringComparison.Ordinal);
            var key = eq > 0 ? part[..eq].Trim() : string.Empty;
            var value = eq > 0 ? part[(eq + 1)..].Trim() : string.Empty;
            if (eq <= 0 || !Key.IsMatch(key) || value.Length == 0 || value.Any(char.IsWhiteSpace))
            {
                problems.Add("\"" + part + "\" is not a key=value pair");
                continue;
            }

            if (PluginKeys.Contains(key))
            {
                problems.Add(key + " is set by the plugin for every scan, so the profile's value is left out");
                continue;
            }

            keys.RemoveAll(k => k.Key == key);
            keys.Add((key, value));
        }

        return (keys, problems);
    }

    /// <summary>What is wrong with the profiles, one line each, for Test paths; empty when nothing is.</summary>
    public static IReadOnlyList<string> Check(IReadOnlyList<ChannelProfile>? profiles)
    {
        var problems = new List<string>();
        for (var i = 0; i < (profiles?.Count ?? 0); i++)
        {
            var profile = profiles![i];
            var name = DisplayName(profile, i);
            if (Patterns(profile.Channels).Count == 0 && Patterns(profile.Groups).Count == 0)
            {
                problems.Add(name + ": no channels or playlist groups, so it never applies");
            }

            problems.AddRange(ParseKeys(profile.IniKeys).Problems.Select(p => name + ": " + p));
        }

        return problems;
    }

    /// <summary>A profile's name, or a stand-in for one left blank.</summary>
    public static string DisplayName(ChannelProfile profile, int index)
        => string.IsNullOrWhiteSpace(profile.Name) ? "profile " + (index + 1).ToString(CultureInfo.InvariantCulture) : profile.Name.Trim();

    /// <summary>Lower case without accents, for comparing names.</summary>
    private static string Fold(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        return builder.ToString();
    }
}
