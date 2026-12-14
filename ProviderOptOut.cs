using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.ComskipSegments.Detection;

/// <summary>
/// Whether the libraries holding a recording turn this plugin's provider off (a library's
/// <i>Disabled media segment providers</i>). Jellyfin then never shows the provider's
/// segments for it, so no automatic scan runs Comskip on it and no live breaks are stored.
/// A recording counts as turned off only when every library whose folders hold it turns the
/// provider off. One in no library yet (a recording in progress may not be) is scanned as
/// before, in case it is added to one. Forced scans don't ask.
/// </summary>
public static class ProviderOptOut
{
    /// <summary>A library as this check sees it: its folders, and the providers it turns off.</summary>
    public sealed record Library(IReadOnlyList<string> Locations, IReadOnlyList<string> DisabledProviders);

    /// <summary>True when every library holding <paramref name="path"/> turns the provider off, and there is at least one.</summary>
    public static bool IsTurnedOff(string? path, IEnumerable<Library> libraries)
    {
        var holding = libraries.Where(l => RecordingRoots.IsUnderAny(path, l.Locations)).ToList();
        return holding.Count > 0
            && holding.All(l => l.DisabledProviders.Contains(Providers.ComskipSegmentProvider.ProviderName, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>The server's libraries, for <see cref="IsTurnedOff(string?, IEnumerable{Library})"/>.</summary>
    public static IReadOnlyList<Library> Libraries(ILibraryManager libraryManager)
        => libraryManager.GetVirtualFolders()
            .Select(f => new Library(f.Locations ?? Array.Empty<string>(), f.LibraryOptions?.DisabledMediaSegmentProviders ?? Array.Empty<string>()))
            .ToList();

    /// <summary>True when every library holding <paramref name="path"/> turns the provider off.</summary>
    public static bool IsTurnedOff(string? path, ILibraryManager libraryManager)
        => !string.IsNullOrEmpty(path) && IsTurnedOff(path, Libraries(libraryManager));
}
