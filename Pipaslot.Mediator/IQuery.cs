using Pipaslot.Mediator.Abstractions;

namespace Pipaslot.Mediator;

/// <summary>
/// Action which reads data without changing state. Handled by <see cref="IQueryHandler{TQuery,TResult}"/> and dispatched
/// via <see cref="IMediator.Execute{TResult}"/>.
/// </summary>
/// <remarks>
/// A ready-made CQRS naming for <see cref="IMediatorAction{TResult}"/>, which is where the contract is documented - notably
/// that <see cref="IMediator.Execute{TResult}"/> hands back an <see cref="IMediatorResponse{TResult}"/> wrapper rather than
/// a bare <typeparamref name="TResult"/>. The mediator dispatches on the root and does not enforce that a query is free
/// of side effects; the name is a promise of the handler.
/// <para>
/// It is independent of <see cref="IRequest{TResponse}"/>: a pipeline registered for <see cref="IRequest"/> does not run
/// for a query. Use <see cref="ICommand"/> or <see cref="ICommand{TResult}"/> for an action which changes state.
/// </para>
/// </remarks>
/// <typeparam name="TResult">Result data returned from handler execution</typeparam>
public interface IQuery<out TResult> : IQuery, IMediatorAction<TResult>;

/// <summary>
/// Marker interface of every <see cref="IQuery{TResult}"/>.
/// Use only for pipeline configuration to define middlewares applicable for all queries.
/// </summary>
/// <remarks>
/// Do not implement this one directly on an action - implement <see cref="IQuery{TResult}"/>, which carries the result
/// type. This non-generic marker exists so that a pipeline or a middleware can be registered for every query at once, for
/// example <c>UseWhenAction&lt;IQuery, CacheMiddleware&gt;()</c>.
/// </remarks>
public interface IQuery : IMediatorAction;
