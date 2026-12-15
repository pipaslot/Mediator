using Pipaslot.Mediator.Abstractions;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Pipaslot.Mediator.Http.Configuration;

/// <summary>
/// Holds the predicate-based HTTP GET allowlist exposed via <see cref="ServerMediatorOptions.HttpGetConditions"/> and
/// decides whether a given action may be invoked over HTTP GET. Kept as its own object rather than fields on
/// <see cref="ServerMediatorOptions"/> itself, mirroring how <see cref="CredibleActionProvider"/> keeps the analogous
/// "is this type credible" decision off the options object.
/// </summary>
/// <remarks>
/// Enumerating the allowlist yields the currently registered conditions, in registration order.
/// <para>
/// Protects against cross-site request forgery: a GET request can be triggered by a link, an image tag or a redirect on
/// another site without the user's consent, so an action that changes state must not be reachable that way. Allow only
/// actions that are safe to repeat and have no side effects (typically queries and file downloads); POST requests are
/// not affected. Until the first condition is registered no action is allowed over GET. To allow every action, as
/// before version 10, register <c>Allow(_ =&gt; true)</c>, which is not recommended for actions changing state.
/// </para>
/// </remarks>
public class HttpGetActionAllowlist : IEnumerable<Func<IMediatorAction, bool>>
{
    private readonly List<Func<IMediatorAction, bool>> _conditions = [];

    /// <inheritdoc />
    public IEnumerator<Func<IMediatorAction, bool>> GetEnumerator() => _conditions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Allow an action to be invoked over HTTP GET when <paramref name="condition"/> returns true for it. Adds to
    /// any conditions already registered; when multiple conditions are registered, an action is allowed if at least
    /// one of them returns true.
    /// </summary>
    /// <param name="condition">Returns true for actions safe to trigger from a plain hyperlink or embedded resource (e.g. a file download query).</param>
    public HttpGetActionAllowlist Allow(Func<IMediatorAction, bool> condition)
    {
        _conditions.Add(condition);
        return this;
    }

    /// <summary>
    /// Removes all registered conditions, restoring the default where no action is allowed over HTTP GET.
    /// </summary>
    public HttpGetActionAllowlist Clear()
    {
        _conditions.Clear();
        return this;
    }

    /// <summary>
    /// Whether <paramref name="action"/> is allowed to be invoked over HTTP GET: true when at least one condition
    /// registered via <see cref="Allow"/> returns true for it, false while no condition is registered. Called by <c>MediatorMiddleware</c> to decide whether to reject an incoming GET request.
    /// </summary>
    public bool IsAllowed(IMediatorAction action)
    {
        return _conditions.Any(condition => condition(action));
    }
}
