using Demo.Server.Application;

namespace Demo.Server.Tests.Application;

/// <summary>
/// The application layer exposes its registrations only. Handlers and services are internal, so a component of the host
/// can not inject a service, which checks no permissions, and bypass the authorization of <c>IMediator</c>. A type made
/// public by mistake fails here, while the compiler would accept it.
/// </summary>
public class DemoApplicationExtensionsTests
{
    [Fact]
    public void ExportedTypes_ApplicationAssembly_OnlyRegistrationExtensions()
    {
        var exported = typeof(DemoApplicationExtensions).Assembly.GetExportedTypes();

        Assert.Equal([typeof(DemoApplicationExtensions)], exported);
    }
}
