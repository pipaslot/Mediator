using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// An action carrying <see cref="Stream"/> properties is sent as multipart form data and the server rebuilds it from the
/// form files. Each test places the streams differently (top level, collection, nested DTO) and the server handler echoes
/// what it read, so a stream lost or swapped on the way shows up as a wrong content. A streamless action is covered by
/// <see cref="RoundTripTests"/>.
/// </summary>
public class MultipartUploadRoundTripTests
{
    [Fact]
    public async Task Execute_SingleTopLevelStream_ServerReadsContent()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new SingleUpload(ToStream("only")));

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal(["only"], response.Result.Contents);
    }

    [Fact]
    public async Task Execute_ThreeStreamsInCollection_ServerReadsEachContentInOrder()
    {
        await using var host = await StartHost();
        var files = new[] { new FileDto("a.txt", ToStream("first")), new FileDto("b.txt", ToStream("second")), new FileDto("c.txt", ToStream("third")) };

        var response = await host.Client.Execute(new BatchUpload(files));

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal(["a.txt:first", "b.txt:second", "c.txt:third"], response.Result.Contents);
    }

    [Fact]
    public async Task Execute_EmptyStreamCollection_ServerReceivesNoFiles()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new BatchUpload([]));

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Empty(response.Result.Contents);
    }

    [Fact]
    public async Task Execute_StreamInNestedDto_ServerReadsContent()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new DocumentUpload(new Document("Report", new FileDto("r.txt", ToStream("nested")))));

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal(["Report/r.txt:nested"], response.Result.Contents);
    }

    private static Task<MediatorTestHost> StartHost()
    {
        return MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(SingleUpload), typeof(BatchUpload), typeof(DocumentUpload)])
                .AddHandlers([typeof(SingleUploadHandler), typeof(BatchUploadHandler), typeof(DocumentUploadHandler)]),
            client: c => c.AddActions([typeof(SingleUpload), typeof(BatchUpload), typeof(DocumentUpload)]));
    }

    private static Stream ToStream(string content) => new MemoryStream(Encoding.UTF8.GetBytes(content));

    private static async Task<string> Read(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return await reader.ReadToEndAsync();
    }

    private record UploadSummary(string[] Contents);

    private record FileDto(string Name, Stream Content);

    private record Document(string Title, FileDto Attachment);

    private record SingleUpload(Stream Content) : IRequest<UploadSummary>;

    private record BatchUpload(FileDto[] Files) : IRequest<UploadSummary>;

    private record DocumentUpload(Document Document) : IRequest<UploadSummary>;

    private class SingleUploadHandler : IRequestHandler<SingleUpload, UploadSummary>
    {
        public async Task<UploadSummary> Handle(SingleUpload action, CancellationToken cancellationToken)
            => new([await Read(action.Content)]);
    }

    private class BatchUploadHandler : IRequestHandler<BatchUpload, UploadSummary>
    {
        public async Task<UploadSummary> Handle(BatchUpload action, CancellationToken cancellationToken)
        {
            var contents = await Task.WhenAll(action.Files.Select(async f => $"{f.Name}:{await Read(f.Content)}"));
            return new UploadSummary(contents);
        }
    }

    private class DocumentUploadHandler : IRequestHandler<DocumentUpload, UploadSummary>
    {
        public async Task<UploadSummary> Handle(DocumentUpload action, CancellationToken cancellationToken)
        {
            var file = action.Document.Attachment;
            return new UploadSummary([$"{action.Document.Title}/{file.Name}:{await Read(file.Content)}"]);
        }
    }
}
