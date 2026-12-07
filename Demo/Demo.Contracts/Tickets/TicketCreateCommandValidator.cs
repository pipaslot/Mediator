namespace Demo.Contracts.Tickets;

public sealed class TicketCreateCommandValidator : AbstractValidator<TicketCreateCommand>
{
    public TicketCreateCommandValidator()
    {
        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(TicketCreateCommand.MaxTitleLength)
            .WithMessage($"Title can not be longer than {TicketCreateCommand.MaxTitleLength} characters.");
    }
}
