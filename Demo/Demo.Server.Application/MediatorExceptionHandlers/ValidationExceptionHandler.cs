using FluentValidation;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Http;
using Pipaslot.Mediator.Middlewares;
using System.Net;

namespace Demo.Server.Application.MediatorExceptionHandlers;

/// <summary>
/// Turns a failed FluentValidation check into error messages of the response with the 400 status code.
/// Raised by <see cref="MediatorMiddlewares.ValidationMiddleware"/>, or by a handler for a rule which needs data
/// the validator does not have.
/// </summary>
internal class ValidationExceptionHandler : IMediatorExceptionHandler<ValidationException>
{
    public Task Handle(ValidationException exception, IMediatorExceptionContext context)
    {
        var errors = exception.Errors.Select(e => e.ErrorMessage).Distinct().ToArray();
        context.Context.AddErrors(errors.Length > 0 ? errors : [exception.Message]);
        context.Context.SetResponseStatusCodeHint((int)HttpStatusCode.BadRequest);
        context.SetHandledWithoutMessage();
        return Task.CompletedTask;
    }
}
