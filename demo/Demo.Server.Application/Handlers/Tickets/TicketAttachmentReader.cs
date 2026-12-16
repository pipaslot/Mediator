using Demo.Server.Application.Services.Tickets;
using Demo.Contracts;
using Demo.Contracts.Tickets;
using FluentValidation;

namespace Demo.Server.Application.Handlers.Tickets;

/// <summary>
/// Reads uploaded attachments into memory. The length declared by the client can not be trusted, so the limit is checked
/// while reading, for every attachment and for all of them together.
/// </summary>
internal static class TicketAttachmentReader
{
    public static async Task<TicketAttachmentFile[]> Read(IReadOnlyCollection<TicketAttachmentUploadDto> uploads, CancellationToken cancellationToken)
    {
        var files = new List<TicketAttachmentFile>(uploads.Count);
        long total = 0;
        foreach (var upload in uploads)
        {
            var file = await Read(upload, TicketAttachmentUploadDto.MaxSize - total, cancellationToken);
            total += file.Content.Length;
            files.Add(file);
        }

        return files.ToArray();
    }

    private static async Task<TicketAttachmentFile> Read(TicketAttachmentUploadDto upload, long maxSize, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await upload.Content.ReadAsync(buffer, cancellationToken)) > 0)
        {
            content.Write(buffer, 0, read);
            if (content.Length > maxSize)
            {
                throw new ValidationException($"Attachments can not be bigger than {TicketAttachmentUploadDto.MaxSize / 1024 / 1024} MB together.");
            }
        }

        var contentType = string.IsNullOrWhiteSpace(upload.ContentType) ? "application/octet-stream" : upload.ContentType;
        return new TicketAttachmentFile(Path.GetFileName(upload.FileName), contentType, content.ToArray());
    }
}
