using Pipaslot.Mediator.Abstractions;

namespace Pipaslot.Mediator;

/// <summary>
/// Defines a handler for a single <see cref="IQuery{TResult}"/> type.
/// Register it with <c>AddHandlers</c>/<c>AddHandlersFromAssemblyOf&lt;T&gt;</c> on the configurator returned by <c>AddMediator</c>.
/// </summary>
/// <remarks>
/// A ready-made CQRS naming for <see cref="IMediatorHandler{TAction,TResult}"/>, which is where the contract is documented -
/// registration, the one-handler-per-action rule, and how to fail an action. Registration registers the handler under the
/// closed <see cref="IMediatorHandler{TAction,TResult}"/> underneath, so implementing that root directly is equally valid.
/// <para>
/// Use <see cref="ICommandHandler{TCommand}"/> or <see cref="ICommandHandler{TCommand,TResult}"/> for an action which
/// changes state.
/// </para>
/// </remarks>
/// <typeparam name="TQuery">The type of query being handled</typeparam>
/// <typeparam name="TResult">The type of result returned by the handler</typeparam>
public interface IQueryHandler<in TQuery, TResult> : IMediatorHandler<TQuery, TResult> where TQuery : IQuery<TResult>;
