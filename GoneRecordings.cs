using System;
using System.IO;
using System.Linq;

namespace Jellyfin.Plugin.ComskipSegments;

/// <summary>
/// Whether a recording that isn't where it was is gone, or only out of reach. One on a network
/// share that didn't mount looks missing too, and what the plugin keeps for it must not go with
/// it. Going up from the file, the first folder that exists tells: one with anything in it is
/// reachable, so the recording was deleted (perhaps with its own folder, as Jellyfin can delete
/// one); an empty one, as a share's mount point is while the share isn't mounted, means it may
/// come back.
/// </summary>
public static class GoneRecordings
{
    /// <summary>True when the file at <paramref name="path"/> is missing and the nearest folder above it that exists has something in it.</summary>
    public static bool IsGone(string? path)
    {
        if (string.IsNullOrEmpty(path) || File.Exists(path))
        {
            return false;
        }

        try
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(path));
            while (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                folder = Path.GetDirectoryName(folder);
            }

            return !string.IsNullOrEmpty(folder) && Directory.EnumerateFileSystemEntries(folder).Any();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false; // can't tell: keep it
        }
    }
}
