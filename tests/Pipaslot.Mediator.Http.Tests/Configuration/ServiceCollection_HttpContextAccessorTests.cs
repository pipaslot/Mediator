using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Http.Internal;

namespace Pipaslot.Mediator.Http.Tests.Configuration;

/// <summary>
/// <c>AddMediatorServer</c> needs an <see cref="IHttpContextAccessor"/> for authorization and direct-call detection. It
/// registers a fallback only when no accessor is registered yet. <c>services.AddHttpContextAccessor()</c> called afterwards
/// is a no-op (it uses TryAdd), which is equivalent since both implementations are filled by ASP.NET Core the same way;
/// an explicit <c>AddSingleton</c> registered afterwards wins.
/// </summary>
public class ServiceCollection_HttpContextAccessorTests
{
    [Fact]
    public void AddMediatorServer_NoAccessorRegistered_RegistersFallbackAccessor()
    {
        var services = new ServiceCollection();

        services.AddMediatorServer();

        Assert.IsType<MediatorHttpContextAccessor>(services.BuildServiceProvider().GetService<IHttpContextAccessor>());
    }

    [Fact]
    public void AddMediatorServer_AccessorRegisteredBefore_KeepsApplicationAccessor()
    {
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();

        services.AddMediatorServer();

        Assert.IsType<HttpContextAccessor>(services.BuildServiceProvider().GetService<IHttpContextAccessor>());
    }

    [Fact]
    public void AddMediatorServer_CustomAccessorAddedAfter_ResolvesCustomAccessor()
    {
        var services = new ServiceCollection();
        var custom = new HttpContextAccessor();

        services.AddMediatorServer();
        services.AddSingleton<IHttpContextAccessor>(custom);

        Assert.Same(custom, services.BuildServiceProvider().GetService<IHttpContextAccessor>());
    }

    [Fact]
    public void AddMediatorClient_NoAccessorRegistered_DoesNotRegisterAccessor()
    {
        var services = new ServiceCollection();

        services.AddMediatorClient();

        Assert.Null(services.BuildServiceProvider().GetService<IHttpContextAccessor>());
    }
}
