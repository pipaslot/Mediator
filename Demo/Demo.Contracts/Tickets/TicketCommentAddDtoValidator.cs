namespace Demo.Contracts.Tickets;

public sealed class TicketCommentAddDtoValidator : AbstractValidator<TicketCommentAddDto>
{
    public TicketCommentAddDtoValidator()
    {
        RuleFor(x => x.Text).NotEmpty();
    }
}
