using Pipaslot.Mediator.Abstractions;

namespace Pipaslot.Mediator;

/// <summary>
/// Defines a handler for a single <see cref="ICommand"/> type, which does not return data.
/// Register it with <c>AddHandlers</c>/<c>AddHandlersFromAssemblyOf&lt;T&gt;</c> on the configurator returned by <c>AddMediator</c>.
/// </summary>
/// <remarks>
/// A ready-made CQRS naming for <see cref="IMediatorHandler{TAction}"/>, which is where the contract is documented -
/// registration, the one-handler-per-action rule, and how to fail an action. Registration registers the handler under the
/// closed <see cref="IMediatorHandler{TAction}"/> underneath, so implementing that root directly is equally valid.
/// <para>
/// Use <see cref="ICommandHandler{TCommand,TResult}"/> for an <see cref="ICommand{TResult}"/>.
/// </para>
/// </remarks>
/// <typeparam name="TCommand">The type of command being handled</typeparam>
public interface ICommandHandler<in TCommand> : IMediatorHandler<TCommand> where TCommand : ICommand;

/// <summary>
/// Defines a handler for a single <see cref="ICommand{TResult}"/> type, which returns data.
/// Register it with <c>AddHandlers</c>/<c>AddHandlersFromAssemblyOf&lt;T&gt;</c> on the configurator returned by <c>AddMediator</c>.
/// </summary>
/// <remarks>
/// A ready-made CQRS naming for <see cref="IMediatorHandler{TAction,TResult}"/>, which is where the contract is
/// documented. Use <see cref="ICommandHandler{TCommand}"/> for a command without a result.
/// </remarks>
/// <typeparam name="TCommand">The type of command being handled</typeparam>
/// <typeparam name="TResult">The type of result returned by the handler</typeparam>
public interface ICommandHandler<in TCommand, TResult> : IMediatorHandler<TCommand, TResult> where TCommand : ICommand<TResult>;
