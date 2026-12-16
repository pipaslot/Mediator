using Pipaslot.Mediator.Abstractions;

namespace Pipaslot.Mediator;

/// <summary>
/// Action which changes state and does not return data. Handled by <see cref="ICommandHandler{TCommand}"/> and
/// dispatched via <see cref="IMediator.Dispatch"/>.
/// </summary>
/// <remarks>
/// A ready-made CQRS naming for <see cref="IMediatorAction"/>, which is where the contract is documented - notably that the
/// action goes to a single handler and that <see cref="IMediator.Dispatch"/> reports failure through the returned
/// <see cref="IMediatorResponse"/> instead of throwing. The mediator dispatches on the root, so this interface adds no
/// behavior; it exists so that CQRS applications do not have to define their own.
/// <para>
/// It is also the marker of every command, including <see cref="ICommand{TResult}"/>. Use it to register a pipeline or a
/// middleware for all commands at once, for example <c>UseWhenAction&lt;ICommand, TransactionMiddleware&gt;()</c>.
/// </para>
/// <para>
/// It is independent of <see cref="IMessage"/>: a pipeline registered for <see cref="IMessage"/> does not run for a
/// command. Use <see cref="IQuery{TResult}"/> for an action which only reads data, and <see cref="ICommand{TResult}"/>
/// for a command whose caller needs a result back, such as the id of a created entity.
/// </para>
/// </remarks>
public interface ICommand : IMediatorAction;

/// <summary>
/// Action which changes state and returns data, such as the id of a created entity. Handled by
/// <see cref="ICommandHandler{TCommand,TResult}"/> and dispatched via <see cref="IMediator.Execute{TResult}"/>.
/// </summary>
/// <remarks>
/// A ready-made CQRS naming for <see cref="IMediatorAction{TResult}"/>, which is where the contract is documented - notably
/// that <see cref="IMediator.Execute{TResult}"/> hands back an <see cref="IMediatorResponse{TResult}"/> wrapper rather than
/// a bare <typeparamref name="TResult"/>. It is an <see cref="ICommand"/>, so pipelines registered for all commands run for
/// it too. Use <see cref="IQuery{TResult}"/> when the action only reads data.
/// </remarks>
/// <typeparam name="TResult">Result data returned from handler execution</typeparam>
public interface ICommand<out TResult> : ICommand, IMediatorAction<TResult>;
