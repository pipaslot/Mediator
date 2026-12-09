using System.ComponentModel.DataAnnotations;

namespace Demo.Contracts.Tickets;

/// <summary>
/// The form of a new comment. Mutable, because the form binds to it directly.
/// </summary>
public sealed record TicketCommentAddDto
{
    [Display(Name = "Comment")]
    public string Text { get; set; } = "";
}
