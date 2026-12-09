namespace Demo.Contracts.Tickets;

public sealed class TicketCreateDtoValidator : AbstractValidator<TicketCreateDto>
{
    public TicketCreateDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(TicketCreateDto.MaxTitleLength);
    }
}
