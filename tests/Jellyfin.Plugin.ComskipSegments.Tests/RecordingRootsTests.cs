using Xunit;

namespace Jellyfin.Plugin.ComskipSegments.Tests;

public class RecordingRootsTests
{
    [Theory]
    [InlineData("/media/dvr/Show/Show S01E01.ts", true)]
    [InlineData("/media/dvr/movie.ts", true)]
    [InlineData("/media/dvr2/movie.ts", false)]
    [InlineData("/media/other/movie.ts", false)]
    [InlineData(null, false)]
    public void IsUnderAnyMatchesWholeFolders(string? path, bool expected)
    {
        Assert.Equal(expected, RecordingRoots.IsUnderAny(path, new[] { "/media/dvr/" }));
    }

    [Fact]
    public void SplitTrimsDropsBlanksAndRepeats()
    {
        Assert.Equal(new[] { "/media/dvr", "/media/movies", "/" }, RecordingRoots.Split(" /media/dvr/ \n\n/media/movies\n/media/dvr\n/\n"));
    }
}
