using Microsoft.AspNetCore.Http;
using Pipaslot.Mediator.Http;
using System.Net.Http.Headers;

namespace Demo.Contracts.Tickets;

/// <summary>
/// Written into the HTTP response as a file instead of the JSON envelope
/// </summary>
public record FileDownload(string FileName, string ContentType, byte[] Content) : IMediatorHttpResult
{
    public async Task ApplyAsync(HttpContext httpContext, CancellationToken cancellationToken)
    {
        var disposition = new ContentDispositionHeaderValue("attachment") { FileNameStar = FileName };
        httpContext.Response.ContentType = ContentType;
        httpContext.Response.Headers["Content-Disposition"] = disposition.ToString();
        httpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
        await httpContext.Response.Body.WriteAsync(Content, 0, Content.Length, cancellationToken);
    }
}
