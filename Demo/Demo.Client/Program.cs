using Demo.Client;
using Demo.Shared;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Pipaslot.Mediator.Http;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
var services = builder.Services;
services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
services.AddAuthorizationCore();
services.AddCascadingAuthenticationState();
services.AddAuthenticationStateDeserialization();

//////// Mediator implementation
services.AddMediatorClient(o =>
    {
        o.Endpoint = Constants.CustomMediatorUrl;
        o.IgnoreReadOnlyProperties = true;
        o.AddContextAccessor = false; // Reduce overhead per every mediator call
    })
    .AddActionsFromAssemblyOf<IHttpGetAllowed>()
    .AddDemoUiMediatorFeatures();
////////

await builder.Build().RunAsync();
