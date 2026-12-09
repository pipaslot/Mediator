using Demo.Contracts;
using Demo.Server.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Http.Configuration;
using Pipaslot.Mediator.Services;

namespace Demo.Server.Tests.Configuration;

/// <summary>
/// The mediator registrations of the Demo as a whole, checked without calling any action: every action of Demo.Contracts
/// has a handler and a policy on the server, and every type the server can return is trusted by the client. A missing
/// registration fails here with the name of the type, while the E2E tests would only see a failed call.
/// </summary>
public class Program_MediatorRegistrationTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public void Verify_EveryActionOfContracts_HasHandlerAndPolicy()
    {
        using var scope = host.ServerServices.CreateScope();
        var checker = scope.ServiceProvider.GetRequiredService<IHandlerExistenceChecker>();

        var exception = Record.Exception(() => checker.Verify(new ExistenceCheckerSetting
        {
            CheckMatchingHandlers = true,
            CheckExistingPolicies = true
        }));

        Assert.Null(exception);
    }

    [Theory]
    [MemberData(nameof(ReturnedTypes))]
    public async Task VerifyCredibility_TypeReturnedByServer_TrustedByClient(Type returnedType)
    {
        await using var client = host.CreateClient();
        var credibleProvider = client.Services.GetRequiredService<ICredibleProvider>();

        var exception = Record.Exception(() => credibleProvider.VerifyCredibility(returnedType));

        Assert.Null(exception);
    }

    /// <summary>
    /// Result types of the actions, and the implementations of the interfaces of Demo.Contracts, which the serializer
    /// transfers as their concrete type (e.g. the items of the ticket timeline)
    /// </summary>
    public static TheoryData<Type> ReturnedTypes()
    {
        var types = typeof(IHttpGetAllowed).Assembly.GetTypes();
        var resultTypes = types
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMediatorAction<>))
            .Select(i => i.GetGenericArguments()[0]);
        var contractInterfaces = types
            .Where(t => t.IsInterface && !typeof(IMediatorAction).IsAssignableFrom(t))
            .ToArray();
        var interfaceImplementations = types
            .Where(t => t is { IsClass: true, IsAbstract: false }
                && !typeof(IMediatorAction).IsAssignableFrom(t)
                && contractInterfaces.Any(i => i.IsAssignableFrom(t)));
        var data = new TheoryData<Type>();
        foreach (var type in resultTypes.Concat(interfaceImplementations).Distinct())
        {
            data.Add(type);
        }

        return data;
    }
}
