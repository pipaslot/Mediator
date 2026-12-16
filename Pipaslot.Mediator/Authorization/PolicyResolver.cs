using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Authorization.Formatting;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Authorization;

internal static class PolicyResolver
{
    internal static async Task CheckPolicies<THandler>(IServiceProvider services, IMediatorAction action, THandler[] handlers,
        CancellationToken cancellationToken)
    {
        var ruleSet = await GetPolicyRules(services, action, handlers, cancellationToken).ConfigureAwait(false);
        if (ruleSet.RuleSets.Count == 0 && ruleSet.Rules.Count == 0)
        {
            throw AuthorizationException.NoAuthorization(action.GetActionName());
        }

        var rootNode = ruleSet.Reduce();
        var access = rootNode
            .Outcome
            .ToAccessType();
        if (access != AccessType.Allow)
        {
            var formatter = services.GetRequiredService<INodeFormatter>();
            var reason = formatter.Format(rootNode);
            throw new AuthorizationRuleNotMetException(ruleSet, reason);
        }
    }

    public static async Task<RuleSet> GetPolicyRules<THandler>(IServiceProvider services, IMediatorAction action, THandler[] handlers,
        CancellationToken cancellationToken)
    {
        var policies = await GetPolicies(action, handlers, cancellationToken).ConfigureAwait(false);
        return await ConvertPoliciesToRules(policies, services, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<RuleSet> ConvertPoliciesToRules(ICollection<IPolicy> policies, IServiceProvider services,
        CancellationToken cancellationToken)
    {
        var rules = new RuleSet(Operator.And);
        foreach (var policy in policies)
        {
            var resolvedRules = await policy.Resolve(services, cancellationToken).ConfigureAwait(false);
            rules.RuleSets.Add(resolvedRules);
        }

        return rules;
    }

    internal static async Task<List<IPolicy>> GetPolicies<THandler>(IMediatorAction action, THandler[] handlers, CancellationToken cancellationToken)
    {
        var result = new List<IPolicy>();
        var actionPolicies = GetActionPolicies(action);
        result.AddRange(actionPolicies);

        var handlerPolicies = await GetHandlerPolicies(action, handlers, cancellationToken).ConfigureAwait(false);
        result.AddRange(handlerPolicies);

        return result;
    }

    internal static bool HasActionPolicies(Type action, object[] handlers)
    {
        if (typeof(IActionAuthorization).IsAssignableFrom(action)
            || GetPolicyAttributes(action).Any())
        {
            return true;
        }

        return handlers.Any(handler => handler is IHandlerAuthorizationMarker || GetPolicyAttributes(handler.GetType()).Any());
    }


    private static IEnumerable<IPolicy> GetActionPolicies(IMediatorAction action)
    {
        if (action is IActionAuthorization aa)
        {
            yield return aa.Authorize();
        }

        var attributes = GetPolicyAttributes(action);
        foreach (var attribute in attributes)
        {
            yield return attribute;
        }
    }

    private static async Task<ICollection<IPolicy>> GetHandlerPolicies<THandler>(IMediatorAction action, THandler[] handlers, CancellationToken cancellationToken)
    {
        var result = new List<IPolicy>();
        var actionType = action.GetType();
        var authorizedHandlers = new HashSet<object>();
        var unauthorizedHandlers = new HashSet<object>();
        foreach (var handler in handlers)
        {
            if (handler is null)
            {
                continue;
            }
            var isAuthorized = false;
            var handlerType = handler.GetType();
            var handlerAttributes = GetPolicyAttributes(handlerType);
            foreach (var attribute in handlerAttributes)
            {
                result.Add(attribute);
                isAuthorized = true;
            }

            if (handler is IHandlerAuthorizationMarker)
            {
                var invokers = HandlerAuthorizationInvokers.Get(handlerType, actionType);
                if (invokers.Sync is not null)
                {
                    var policy = invokers.Sync(handler, action)
                                 ?? throw MediatorException.NullInsteadOfPolicy(handlerType.FullName ?? string.Empty);
                    result.Add(policy);
                    isAuthorized = true;
                }

                if (invokers.Async is not null)
                {
                    var task = invokers.Async(handler, action, cancellationToken)
                               ?? throw MediatorException.NullInsteadOfPolicy(handlerType.FullName ?? string.Empty);
                    var policy = await task.ConfigureAwait(false)
                                 ?? throw MediatorException.NullInsteadOfPolicy(handlerType.FullName ?? string.Empty);
                    result.Add(policy);
                    isAuthorized = true;
                }
            }

            if (isAuthorized)
            {
                authorizedHandlers.Add(handler);
            }
            else
            {
                unauthorizedHandlers.Add(handler);
            }
        }

        if (authorizedHandlers.Any() && unauthorizedHandlers.Any())
        {
            throw AuthorizationException.UnauthorizedHandler(unauthorizedHandlers);
        }

        return result;
    }

    private static IPolicy[] GetPolicyAttributes(IMediatorAction action)
    {
        return GetPolicyAttributes(action.GetType());
    }

    /// <summary>
    /// Policy attributes declared on the type and on its interfaces, read once per type.
    /// The instances are shared by all calls, which is safe because a policy only describes the rule
    /// and is evaluated per call by <see cref="IPolicy.Resolve"/>.
    /// </summary>
    private static IPolicy[] GetPolicyAttributes(Type type)
    {
        return PolicyAttributeCache.GetOrAdd(type, ReadPolicyAttributes);
    }

    private static readonly ConcurrentDictionary<Type, IPolicy[]> PolicyAttributeCache = new();

    private static IPolicy[] ReadPolicyAttributes(Type type)
    {
        return type
            .GetCustomAttributes(true)
            .Union(type
                .GetInterfaces()
                .SelectMany(i => i.GetCustomAttributes(true)))
            .Where(a => a is IPolicy)
            .Cast<IPolicy>()
            .ToArray();
    }
}
