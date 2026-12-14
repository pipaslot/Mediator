using System.ComponentModel.DataAnnotations;

namespace Demo.Contracts.Tickets;

/// <summary>
/// The form of a new ticket. Mutable, because the form binds to it directly.
/// </summary>
public sealed record TicketCreateDto
{
    public const int MaxTitleLength = 100;

    [Display(Name = "Title")]
    public string Title { get; set; } = "";

    [Display(Name = "Description")]
    public string Description { get; set; } = "";
}
