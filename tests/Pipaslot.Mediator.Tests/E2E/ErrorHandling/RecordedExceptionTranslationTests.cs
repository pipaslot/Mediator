using Microsoft.Extensions.Logging;
using Pipaslot.Mediator.Middlewares;
using Pipaslot.Mediator.Notifications;
using Pipaslot.Mediator.Tests.ValidActions;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Tests.E2E.ErrorHandling;

/// <summary>
/// A middleware fails the action by recording an exception via <c>context.AddException</c> instead of throwing it,
/// and the caller uses <see cref="IMediator.Dispatch"/>/<see cref="IMediator.Execute{TResult}"/>. The recorded
/// exception must be translated exactly like a thrown one (typed handler, otherwise the generic message), so the
/// caller never gets a failure without a message. Differs from <c>ExceptionsRethrowBridgeTests</c>, which covers the
/// <c>*Unhandled</c> rethrow of the same recorded exceptions, and from
/// <c>HandlerThrowsWithRegisteredExceptionHandlerTests</c>, where the exception is thrown.
/// </summary>
public class RecordedExceptionTranslationTests
{
    [Fact]
    public async Task Execute_RecordedExceptionWithRegisteredHandler_ResultsContainTranslatedMessage()
    {
        var sut = Factory.CreateMediator(c => c
            .AddExceptionHandler<RecordedExceptionHandler>()
            .Use<RecordMiddleware>());

        var result = await sut.Execute(new SingleHandler.Request(false));

        Assert.False(result.Success);
        Assert.Equal(RecordedExceptionHandler.TranslatedMessage, result.GetErrorMessage());
    }

    [Fact]
    public async Task Dispatch_RecordedExceptionWithRegisteredHandler_ResultsContainTranslatedMessage()
    {
        var sut = Factory.CreateMediator(c => c
            .AddExceptionHandler<RecordedExceptionHandler>()
            .Use<RecordMiddleware>());

        var result = await sut.Dispatch(new SingleHandler.Message(false));

        Assert.False(result.Success);
        Assert.Equal(RecordedExceptionHandler.TranslatedMessage, result.GetErrorMessage());
    }

    [Fact]
    public async Task Execute_RecordedExceptionWithoutHandler_ResultsContainGenericMessage()
    {
        var sut = Factory.CreateMediator(c => c.Use<RecordMiddleware>());

        var result = await sut.Execute(new SingleHandler.Request(false));

        Assert.False(result.Success);
        Assert.Equal(Mediator.GenericErrorMessage, result.GetErrorMessage());
    }

    [Fact]
    public async Task Execute_RecordedExceptionWithoutHandler_LogsRecordedExceptionAsError()
    {
        var (sut, logger) = Factory.CreateMediatorWithLogger(c => c.Use<RecordMiddleware>());

        await sut.Execute(new SingleHandler.Request(false));

        var entry = Assert.Single(logger.Entries, e => e.Level == LogLevel.Error);
        Assert.IsType<RecordedException>(entry.Exception);
    }

    [Fact]
    public async Task Execute_TwoRecordedExceptionsWithoutHandler_ResultsContainGenericMessageOnce()
    {
        var sut = Factory.CreateMediator(c => c.Use<RecordTwoMiddleware>());

        var result = await sut.Execute(new SingleHandler.Request(false));

        Assert.False(result.Success);
        Assert.Single(result.Results.OfType<Notification>());
    }

    /// <summary>
    /// <c>AddError</c> together with <c>AddException</c>: the middleware already wrote the message for the user, so an
    /// unmapped recorded exception must not append the generic message next to it.
    /// </summary>
    [Fact]
    public async Task Execute_RecordedExceptionWithOwnErrorAndWithoutHandler_ResultsContainOnlyOwnMessage()
    {
        var sut = Factory.CreateMediator(c => c.Use<RecordWithOwnErrorMiddleware>());

        var result = await sut.Execute(new SingleHandler.Request(false));

        Assert.False(result.Success);
        Assert.Equal(RecordWithOwnErrorMiddleware.OwnMessage, result.GetErrorMessage());
    }

    [Fact]
    public async Task Dispatch_RecordedExceptionThenStatusResetToSucceeded_IsNotTranslated()
    {
        var sut = Factory.CreateMediator(c => c
            .AddExceptionHandler<RecordedExceptionHandler>()
            .Use<RecordThenSucceedMiddleware>());

        var result = await sut.Dispatch(new SingleHandler.Message(false));

        Assert.True(result.Success);
        Assert.Empty(result.Results);
    }

    private class RecordedException() : Exception("internal detail of the recorded exception");

    private class RecordedExceptionHandler : IMediatorExceptionHandler<RecordedException>
    {
        public const string TranslatedMessage = "translated recorded exception";

        public Task Handle(RecordedException exception, IMediatorExceptionContext context)
        {
            context.SetHandled(TranslatedMessage);
            return Task.CompletedTask;
        }
    }

    // The Record* middlewares never call next(), so no handler is ever reached - none registered.
    private class RecordMiddleware : IMediatorMiddleware
    {
        public Task Invoke(MediatorContext context, MiddlewareDelegate next)
        {
            context.AddException(new RecordedException());
            return Task.CompletedTask;
        }
    }

    private class RecordTwoMiddleware : IMediatorMiddleware
    {
        public Task Invoke(MediatorContext context, MiddlewareDelegate next)
        {
            context.AddException(new RecordedException());
            context.AddException(new InvalidOperationException("second internal detail"));
            return Task.CompletedTask;
        }
    }

    private class RecordWithOwnErrorMiddleware : IMediatorMiddleware
    {
        public const string OwnMessage = "message written for the user";

        public Task Invoke(MediatorContext context, MiddlewareDelegate next)
        {
            context.AddError(OwnMessage);
            context.AddException(new RecordedException());
            return Task.CompletedTask;
        }
    }

    private class RecordThenSucceedMiddleware : IMediatorMiddleware
    {
        public Task Invoke(MediatorContext context, MiddlewareDelegate next)
        {
            context.AddException(new RecordedException());
            context.Status = ExecutionStatus.Succeeded;
            return Task.CompletedTask;
        }
    }
}
