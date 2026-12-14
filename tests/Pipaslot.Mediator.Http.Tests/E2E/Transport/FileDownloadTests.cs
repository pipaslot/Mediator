using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// A browser follows the GET link of an action whose handler returns <see cref="MediatorFileResult"/>, and receives the file
/// instead of the JSON envelope. Unlike <see cref="RoundTripTests"/>, the response is read by plain HTTP, as the browser does.
/// </summary>
public class FileDownloadTests
{
    private const string Content = "id;title\n1;Printer";

    [Fact]
    public async Task Get_FileFromBytes_ReturnsContent()
    {
        await using var host = await StartHost();

        var response = await Download(host, new DownloadFile(FromStream: false));

        Assert.Equal(Content, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Get_FileFromStream_ReturnsContent()
    {
        await using var host = await StartHost();

        var response = await Download(host, new DownloadFile(FromStream: true));

        Assert.Equal(Content, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Get_File_ReturnsContentTypeAndLength()
    {
        await using var host = await StartHost();

        var response = await Download(host, new DownloadFile(FromStream: false));

        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Encoding.UTF8.GetByteCount(Content), response.Content.Headers.ContentLength);
    }

    [Fact]
    public async Task Get_FileWithNonAsciiName_ReturnsEncodedAttachmentName()
    {
        await using var host = await StartHost();

        var response = await Download(host, new DownloadFile(FromStream: false));

        var disposition = response.Content.Headers.ContentDisposition;
        Assert.Equal("attachment", disposition?.DispositionType);
        Assert.Equal("přehled.csv", disposition?.FileNameStar);
    }

    [Fact]
    public async Task Get_File_ForbidsContentSniffing()
    {
        await using var host = await StartHost();

        var response = await Download(host, new DownloadFile(FromStream: false));

        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }

    private static async Task<HttpResponseMessage> Download(MediatorTestHost host, DownloadFile action)
    {
        using var http = host.CreateHttpClient();
        var response = await http.GetAsync(host.ClientUrlFormatter.FormatHttpGet(action));
        response.EnsureSuccessStatusCode();
        return response;
    }

    private static Task<MediatorTestHost> StartHost()
    {
        return MediatorTestHost.Start(
            server: s => s.AddActions([typeof(DownloadFile)]).AddHandlers([typeof(DownloadFileHandler)]),
            client: c => c.AddActions([typeof(DownloadFile)]),
            serverOptions: o => o.HttpGetConditions.Allow(a => a is DownloadFile));
    }

    private record DownloadFile(bool FromStream) : IRequest<MediatorFileResult>;

    private class DownloadFileHandler : IRequestHandler<DownloadFile, MediatorFileResult>
    {
        public Task<MediatorFileResult> Handle(DownloadFile action, CancellationToken cancellationToken)
        {
            var bytes = Encoding.UTF8.GetBytes(Content);
            var file = action.FromStream
                ? new MediatorFileResult("přehled.csv", "text/csv", new MemoryStream(bytes))
                : new MediatorFileResult("přehled.csv", "text/csv", bytes);
            return Task.FromResult(file);
        }
    }
}
