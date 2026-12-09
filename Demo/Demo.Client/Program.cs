using Demo.Client;
using Demo.Contracts;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Pipaslot.Mediator;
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
        // CSRF protection: the server rejects POST requests without this header
        o.SendClientHeader = true;
        // Deserialize only known types. Result types of the actions are trusted automatically, but not
        // the implementations of interfaces nested in them, like the items of the ticket timeline.
        o.AddCredibleResultAssemblyOf<IHttpGetAllowed>();
    })
    .AddActionsFromAssemblyOf<IHttpGetAllowed>()
    // A cancelled HTTP call is expected, not an unexpected error
    .AddExceptionHandler<OperationCanceledExceptionHandler>()
    .AddDemoUiMediatorFeatures();
////////

// The forms validate by the same validators as the server
services.AddContractValidators();

await builder.Build().RunAsync();
