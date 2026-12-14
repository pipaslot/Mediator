using Microsoft.AspNetCore.Http;
using NSubstitute;
using System;
using System.IO;
using System.IO.Pipelines;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.Fakes;

internal class FakeResponse(bool hasStarted = false) : HttpResponse
{
    public override HttpContext HttpContext => throw new NotImplementedException();

    public override int StatusCode { get; set; } = 200;

    public override IHeaderDictionary Headers => throw new NotImplementedException();

    public override Stream Body { get; set; } = Substitute.For<Stream>();
    public override long? ContentLength { get; set; }
    public override string? ContentType { get; set; } = string.Empty;

    public override IResponseCookies Cookies => throw new NotImplementedException();

    public override bool HasStarted => hasStarted;

    // The shared framework's WriteAsync(string) starts the response and writes through BodyWriter
    public override PipeWriter BodyWriter => _bodyWriter ??= PipeWriter.Create(Body);
    private PipeWriter? _bodyWriter;

    public override Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public override void OnCompleted(Func<object, Task> callback, object state)
    {
        throw new NotImplementedException();
    }

    public override void OnStarting(Func<object, Task> callback, object state)
    {
        throw new NotImplementedException();
    }

    public override void Redirect(string location, bool permanent)
    {
        throw new NotImplementedException();
    }
}