using Demo.Contracts;
using Demo.Server.Infrastructure.Exceptions;
using Pipaslot.Mediator.Middlewares;

namespace Demo.Server.MediatorMiddlewares;

public class ValidatorMiddleware : IMediatorMiddleware
{
    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        if (context.Action is IValidable validable)
        {
            var errors = validable.Validate();
            if (errors.Any())
            {
                // Thrown, not just recorded into the context: only a thrown exception reaches the exception handler
                // which turns the errors into messages of the response
                throw new ValidationException(errors);
            }
        }

        await next(context);
    }
}
