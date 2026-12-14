using System;
using System.IO;

namespace Pipaslot.Mediator.Http.Tests;

/// <summary>
/// Reading the content of <see cref="MediatorFileResult"/> in-process, without an HTTP response. The response written for
/// a GET link is covered by <c>E2E/Transport/FileDownloadTests</c>.
/// </summary>
public class MediatorFileResultTests
{
    [Fact]
    public void OpenReadStream_FromBytesTwice_ReturnsContentBothTimes()
    {
        var file = new MediatorFileResult("a.txt", "text/plain", [1, 2, 3]);
        using var first = file.OpenReadStream();

        using var second = file.OpenReadStream();

        Assert.Equal(3, second.Length);
    }

    [Fact]
    public void OpenReadStream_FromStreamTwice_Throws()
    {
        var file = new MediatorFileResult("a.txt", "text/plain", new MemoryStream([1, 2, 3]));
        using var first = file.OpenReadStream();

        Assert.Throws<InvalidOperationException>(() => file.OpenReadStream());
    }

    [Fact]
    public void Dispose_UnreadStream_DisposesStream()
    {
        var stream = new MemoryStream([1, 2, 3]);
        var file = new MediatorFileResult("a.txt", "text/plain", stream);

        file.Dispose();

        Assert.False(stream.CanRead);
    }

    [Fact]
    public void Dispose_StreamAlreadyRead_LeavesStreamToReader()
    {
        var stream = new MemoryStream([1, 2, 3]);
        var file = new MediatorFileResult("a.txt", "text/plain", stream);
        using var read = file.OpenReadStream();

        file.Dispose();

        Assert.True(read.CanRead);
    }
}
