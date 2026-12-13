using Xunit;

namespace Jellyfin.Plugin.ComskipSegments.Tests;

public sealed class GoneRecordingsTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("csseg-gone-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void ARecordingThatIsThereIsNotGone()
    {
        Assert.False(GoneRecordings.IsGone(File(Path.Combine("dvr", "Show", "a.ts"))));
    }

    [Fact]
    public void AMissingFileBesideOthersIsGone()
    {
        File(Path.Combine("dvr", "Show", "b.ts"));
        Assert.True(GoneRecordings.IsGone(Path.Combine(_root, "dvr", "Show", "a.ts")));
    }

    [Fact]
    public void ARecordingDeletedWithItsFolderIsGone()
    {
        File(Path.Combine("dvr", "Other", "b.ts"));
        Assert.True(GoneRecordings.IsGone(Path.Combine(_root, "dvr", "Show", "a.ts")));
    }

    [Fact]
    public void ARecordingOnAShareThatDidNotMountIsNotGone()
    {
        Directory.CreateDirectory(Path.Combine(_root, "share")); // the empty mount point
        Assert.False(GoneRecordings.IsGone(Path.Combine(_root, "share", "Show", "a.ts")));
        Assert.False(GoneRecordings.IsGone(Path.Combine(_root, "share", "a.ts")));
    }

    private string File(string relative)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllBytes(path, new byte[] { 0x47 });
        return path;
    }
}
