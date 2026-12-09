using Demo.Client;
using Demo.Contracts;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
var services = builder.Services;
services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
services.AddAuthorizationCore();
services.AddCascadingAuthenticationState();
services.AddAuthenticationStateDeserialization();

//////// Mediator implementation
services.AddDemoMediatorClient()
    .AddDemoUiMediatorFeatures();
////////

// The forms validate by the same validators as the server
services.AddContractValidators();

await builder.Build().RunAsync();
