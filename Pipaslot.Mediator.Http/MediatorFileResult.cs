using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http;

/// <summary>
/// A file written into the HTTP response as a download (<c>Content-Disposition: attachment</c>) instead of the JSON
/// <see cref="IMediatorResponse"/>. Return it from a handler of an action requested by an HTTP GET link, see
/// <see cref="IMediatorUrlFormatter.FormatHttpGet"/>.
/// </summary>
/// <remarks>
/// <para>
/// A ready-made <see cref="IMediatorHttpResult"/> for the common case. Implement <see cref="IMediatorHttpResult"/>
/// yourself for anything else: a file shown inline in the browser, caching headers, range requests.
/// </para>
/// <para>
/// The file is always sent as an attachment with <c>X-Content-Type-Options: nosniff</c>, so that a browser never
/// renders an uploaded HTML or script file in the origin of the application. The file name is encoded
/// (<c>filename*</c>), it cannot inject headers.
/// </para>
/// <para>
/// Applied only to the root HTTP call, like every <see cref="IMediatorHttpResult"/>. An in-process caller (Blazor
/// Server, prerendering, a test) gets the object itself and reads it by <see cref="OpenReadStream"/>.
/// </para>
/// </remarks>
public sealed class MediatorFileResult : IMediatorHttpResult, IDisposable
{
    private readonly byte[]? _content;
    private Stream? _stream;

    /// <summary>
    /// A file held in memory. It can be read any number of times.
    /// </summary>
    /// <param name="fileName">Name offered by the browser when saving the file</param>
    /// <param name="contentType">MIME type of the content, e.g. <c>text/csv</c></param>
    /// <param name="content">Content of the file</param>
    public MediatorFileResult(string fileName, string contentType, byte[] content)
    {
        FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
        ContentType = contentType ?? throw new ArgumentNullException(nameof(contentType));
        _content = content ?? throw new ArgumentNullException(nameof(content));
    }

    /// <summary>
    /// A file copied from a stream into the response, without loading it into memory. The stream can be read once,
    /// and is disposed by this object: after the response is written, or by <see cref="Dispose"/>.
    /// </summary>
    /// <param name="fileName">Name offered by the browser when saving the file</param>
    /// <param name="contentType">MIME type of the content, e.g. <c>application/pdf</c></param>
    /// <param name="content">Readable stream with the content, positioned at its start</param>
    public MediatorFileResult(string fileName, string contentType, Stream content)
    {
        FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
        ContentType = contentType ?? throw new ArgumentNullException(nameof(contentType));
        _stream = content ?? throw new ArgumentNullException(nameof(content));
    }

    /// <summary>
    /// Name offered by the browser when saving the file
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// MIME type of the content
    /// </summary>
    public string ContentType { get; }

    /// <summary>
    /// Returns the content. A file created from bytes returns a new read-only stream on every call, a file created
    /// from a stream returns that stream once and throws <see cref="InvalidOperationException"/> after.
    /// The caller disposes the returned stream.
    /// </summary>
    public Stream OpenReadStream()
    {
        if (_content is not null)
        {
            return new MemoryStream(_content, writable: false);
        }

        var stream = _stream ?? throw new InvalidOperationException($"The content of the file '{FileName}' was already read.");
        _stream = null;
        return stream;
    }

    /// <summary>
    /// Writes the content type, the attachment headers and the content into the response of the root request.
    /// </summary>
    /// <param name="httpContext">HTTP context of the root request</param>
    /// <param name="cancellationToken">Signals that the HTTP request was aborted</param>
    public async Task ApplyAsync(HttpContext httpContext, CancellationToken cancellationToken)
    {
        var response = httpContext.Response;
        response.ContentType = ContentType;
        response.Headers["Content-Disposition"] = new ContentDispositionHeaderValue("attachment") { FileNameStar = FileName }.ToString();
        response.Headers["X-Content-Type-Options"] = "nosniff";
        var stream = OpenReadStream();
        await using (stream.ConfigureAwait(false))
        {
            if (stream.CanSeek)
            {
                response.ContentLength = stream.Length - stream.Position;
            }

            await stream.CopyToAsync(response.Body, 81920, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Disposes the stream the file was created from, unless it was already read by <see cref="OpenReadStream"/>.
    /// </summary>
    public void Dispose()
    {
        _stream?.Dispose();
        _stream = null;
    }
}
