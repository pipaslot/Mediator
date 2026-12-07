namespace Demo.Contracts.Tickets;

public sealed class TicketCommentAddCommandValidator : AbstractValidator<TicketCommentAddCommand>
{
    public TicketCommentAddCommandValidator()
    {
        RuleFor(x => x.Text).NotEmpty().WithMessage("Comment can not be empty.");
    }
}
