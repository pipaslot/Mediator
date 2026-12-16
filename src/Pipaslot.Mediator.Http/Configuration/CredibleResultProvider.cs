using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Http.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace Pipaslot.Mediator.Http.Configuration;

internal class CredibleResultProvider(MediatorConfigurator configurator, IEnumerable<Type> trustedTypes, IEnumerable<Assembly> trustedAssemblies)
    : ICredibleProvider
{
    private readonly HashSet<Type> _trustedTypes = [..trustedTypes];
    private readonly HashSet<Assembly> _trustedAssemblies = [..trustedAssemblies];
    private HashSet<Type>? _actionResultTypes;

    public void VerifyCredibility(Type resultType)
    {
        if (_trustedTypes.Contains(resultType)
            || _trustedAssemblies.Contains(resultType.Assembly))
        {
            return;
        }

        var collectionItem = ContractSerializerTypeHelper.GetEnumeratedType(resultType);
        if (collectionItem != null
            && (_trustedTypes.Contains(collectionItem)
                || _trustedAssemblies.Contains(collectionItem.Assembly)))
        {
            return;
        }

        // Built on first use, so actions registered after AddMediatorClient are included. Concurrent first responses may
        // each build the set, but only one instance is published and every reader sees it fully built.
        var actionResultTypes = LazyInitializer.EnsureInitialized(ref _actionResultTypes, BuildActionResultTypes);

        if (actionResultTypes.Contains(resultType))
        {
            return;
        }

        if (collectionItem != null
            && actionResultTypes.Contains(collectionItem))
        {
            return;
        }

        throw MediatorHttpException.CreateForUnregisteredResultType(collectionItem ?? resultType);
    }

    private HashSet<Type> BuildActionResultTypes()
    {
        // Cheap: result types were resolved when the actions were registered, this only collects them into a set
        var types = configurator.ReflectionCache.GetRequestActionTypes()
            .Select(t => configurator.ReflectionCache.GetRequestResultType(t)!)
            .Select(t => ContractSerializerTypeHelper.GetEnumeratedType(t) ?? t);
        return [..types];
    }
}