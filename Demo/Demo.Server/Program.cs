using Demo.Client;
using Demo.Contracts;
using Demo.Contracts.Tickets;
using Demo.Server;
using Demo.Server.Components;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Demo.Server.MediatorExceptionHandlers;
using Demo.Server.MediatorMiddlewares;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Http;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

services.Configure<DemoOptions>(builder.Configuration.GetSection(DemoOptions.SectionName));
services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();
services.AddResponseCompression();
// The mediator endpoint reads the whole multipart body before the handler can check the attachment size.
// Stop the upload as soon as the body exceeds the largest attachment, instead of buffering up to 128 MB to disk.
const long maxRequestBodySize = TicketAttachmentUploadDto.MaxSize + 64 * 1024;
services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = maxRequestBodySize);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = maxRequestBodySize);

// A cookie works for prerendering, for the SignalR circuit and for same-origin fetch from WebAssembly
services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        // Reject the cookie of a signed out session, also when it is replayed from another tab or device
        o.Events.OnValidatePrincipal = context =>
        {
            var sessions = context.HttpContext.RequestServices.GetRequiredService<UserSessionStore>();
            if (context.Principal is not null && !sessions.IsActive(context.Principal))
            {
                context.RejectPrincipal();
            }

            return Task.CompletedTask;
        };
    });
services.AddAuthorization();
services.AddCascadingAuthenticationState();
services.AddSingleton<UserSessionStore>();
// A circuit learns that its session was signed out elsewhere
services.AddScoped<AuthenticationStateProvider, SessionRevalidatingAuthenticationStateProvider>();

//////// Mediator implementation
var mediator = services.AddMediatorServer(o =>
    {
        o.Endpoint = Constants.CustomMediatorUrl;
        o.IgnoreReadOnlyProperties = true;
        o.HttpGetConditions.Allow(action => action is IHttpGetAllowed);
        // CSRF protection: a cross-site form or text/plain POST cannot add the header sent by the mediator client
        o.RequireClientHeader = true;
    })
    .AddActionsFromAssemblyOf<IHttpGetAllowed>()
    .AddHandlersFromAssemblyOf<Program>()
    .AddExceptionHandler<OperationCanceledExceptionHandler>()
    .AddExceptionHandler<AuthorizationExceptionHandler>()
    .AddExceptionHandler<TicketConflictExceptionHandler>()
    // Other exceptions reach the client as a generic message, their detail goes to the log only.
    // Do not register LegacyExceptionMessageHandler: it would send internal exception messages to the client.
    .AddExceptionHandler<ValidationExceptionHandler>();
// Log all unhandled exceptions via ILogger.
mediator.UseExceptionLogging();
mediator
    // UI components call the mediator in-process during prerendering and in the InteractiveServer mode
    // Authorization results are cached only in a circuit, an HTTP request (incl. prerendering) has a short-lived scope
    .AddDemoUiMediatorFeatures(isLongLivedScope: services => services.GetRequiredService<CircuitUser>().Principal is not null)
    // Inside the notification receiver registered above, so that the notification it adds is published
    .Use<SuccessNotificationMiddleware>()
    // Authorize every call, not only the HTTP ones: in-process calls from UI components carry user input too
    .UseAuthorization()
    .Use<CallStackLoggerMiddleware>()
    .Use<ValidationMiddleware>()
    .UseWhenAction<TicketCustomerNotifyCommand>(s => s.UseDirectHttpCallProtection())
    .UseWhenAction<TicketExternalSyncCommand>(s => s.UseDirectHttpCallProtection())
    .UseWhenAction<ITicketCommand>(s => s.Use<AuditMiddleware>());
////////

// Validators live in Contracts, the forms of the client validate the same rules
services.AddContractValidators();
services.AddSingleton<TicketStore>();
services.AddSingleton<VendorHelpdeskClient>();
services.AddScoped<CurrentUser>();

// Must follow AddMediatorServer, which registers an accessor reading HttpContext only
services.AddScoped<CircuitUser>();
services.AddScoped<CircuitHandler, CircuitUserHandler>();
services.Replace(ServiceDescriptor.Scoped<IClaimPrincipalAccessor, CircuitClaimPrincipalAccessor>());

var app = builder.Build();
var isDev = app.Environment.IsDevelopment();

if (isDev)
{
    app.UseDeveloperExceptionPage();
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseResponseCompression();
app.UseAuthentication();

//////// Mediator implementation
app.UseMediator(isDev, isDev);
////////
app.UseRouting();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Demo.Client._Imports).Assembly);
app.Run();
