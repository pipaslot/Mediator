using System;
using System.Threading.Tasks;

namespace Pipaslot.Mediator;

/// <summary>
/// Opt-in exception handler restoring the pre-"safe by default" behavior (see <see cref="IMediatorExceptionContext"/>):
/// reports every otherwise-untranslated exception's own <see cref="Exception.Message"/> verbatim to
/// <see cref="IMediator.Dispatch"/>/<see cref="IMediator.Execute{TResult}"/> callers, instead of the generic message the
/// boundary uses by default. A temporary migration bridge, not suitable for production.
/// </summary>
/// <remarks>
/// <para>
/// <b>Do not keep it registered in production.</b> It re-opens the exact leak the safe-by-default boundary exists to close:
/// <c>Exception.Message</c> routinely contains connection strings, file paths, SQL fragments, or entity identifiers, and in
/// Client-Server usage that message is serialized straight to a browser. Use it only while migrating callers that depended
/// on the old behavior, then remove it. Marked obsolete and scheduled for removal in version 11.
/// </para>
/// <para>
/// Use instead: typed <see cref="IMediatorExceptionHandler{TException}"/> registrations for the specific exception types
/// you want to translate into a client-facing message (e.g. a domain validation exception), and let every other exception
/// fall back to the generic message.
/// </para>
/// <para>
/// Registered for <see cref="Exception"/>, so it becomes the catch-all for every exception type that has no more specific
/// handler, the same way a hand-written <c>catch (Exception e) { context.AddError(e.Message); }</c> middleware used to.
/// Registration order does not matter: exception handler resolution always picks the most specific registered type for the
/// thrown exception, so a handler registered for a narrower type wins over this one - see
/// <see cref="Configuration.IMediatorConfigurator.AddExceptionHandler{THandler}"/>.
/// </para>
/// </remarks>
[Obsolete("Reports Exception.Message to the client, which can leak internal details. Register typed IMediatorExceptionHandler<TException> handlers instead. Will be removed in version 11.")]
public class LegacyExceptionMessageHandler : IMediatorExceptionHandler<Exception>
{
    /// <inheritdoc/>
    public Task Handle(Exception exception, IMediatorExceptionContext context)
    {
        context.SetHandled(exception.Message);
        return Task.CompletedTask;
    }
}
