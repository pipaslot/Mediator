# Mediator Helpdesk demo

A small helpdesk built as a Blazor Web App. Customers create tickets with attachments and comment on them, agents assign and close them. The pages and the mediator actions are written once and run in every interactive render mode; which one is used is a matter of configuration.

| Project | Content |
|---|---|
| `Demo.Shared` | actions and their results |
| `Demo.Client` | pages, components and UI mediator middlewares, `AddMediatorClient` |
| `Demo.Server` | host, handlers, server mediator middlewares, cookie authentication, in-memory data, `AddMediatorServer` |

## Run it

```bash
dotnet run --project Demo/Demo.Server --launch-profile wasm
```

The profiles are `server`, `wasm`, `wasm-noprerender` and `auto`, all on `http://localhost:5000`. They set `Demo__RenderMode` (`Server`, `WebAssembly`, `Auto`) and `Demo__Prerender`. The badge in the top bar shows the configured mode and where the page runs right now.

Sign in without a password as `alice` or `carol` (customers), `bob` (agent) or `admin`. Data are lost when the application stops.

## Render modes

| Mode | Where components run | How `IMediator` calls are executed |
|---|---|---|
| Static SSR (the sign in and sign out pages only) | server, during the HTTP request | in-process |
| `Server` | server, over a SignalR circuit | in-process, without a current `HttpContext` |
| `WebAssembly` with prerendering | first on the server, then in the browser | in-process while prerendering, then HTTP |
| `WebAssembly` without prerendering | browser | HTTP |
| `Auto` | server on the first visit, browser once the runtime is downloaded | in-process, after a later page load HTTP |

File downloads and the CSV export are plain links, so they are HTTP GET requests to the server in every mode.

## Advantages and disadvantages

| Mode | Advantages | Disadvantages |
|---|---|---|
| `Server` | Nothing to download, so it starts quickly. No serialization or HTTP round trip per mediator call. Client code is not shipped to the browser. | Every user holds a circuit and its memory on the server. Every UI event goes over the network, so latency is felt. A lost connection stops the application. Scaling out needs sticky sessions. |
| `WebAssembly` with prerendering | Content is visible before the runtime is downloaded. UI events are handled in the browser and the server stays stateless. | The page is visible before it responds to input. Components run twice and must work in both hosts. Data are loaded twice unless the state is persisted. |
| `WebAssembly` without prerendering | One execution environment for the pages, the simplest to reason about. Data are loaded once. | Nothing but a loading indicator until the runtime starts. |
| `Auto` | Quick first visit and browser execution afterwards. | Both runtimes have to be supported and tested. The same page behaves according to either of the two columns above. |

## Limitations and what the demo does about them

### Components running on the server (`Server`, `Auto`, prerendering)

- **There is no current `HttpContext` inside a circuit.** The accessor registered by `AddMediatorServer` reads the user from it, so the demo replaces `IClaimPrincipalAccessor` by [CircuitClaimPrincipalAccessor](Demo.Server/Auth/CircuitClaimPrincipalAccessor.cs).
- **The user of a circuit does not change with the cookie.** Signing in and out are static pages which reload the application. The demo does not end the circuit of an expired or revoked cookie; use `RevalidatingServerAuthenticationStateProvider` for that.
- **There is no HTTP boundary between the UI and the handlers.** `UseAuthorization()` therefore runs for every call. `UseDirectHttpCallProtection()` guards the HTTP endpoint only, a component on the server can call such an action.
- **Scoped services live as long as the circuit** and are shared by all its mediator calls.
- **UI middlewares must keep their state per scope**, a singleton is shared by all users. This is why the demo registers `Use<ActionEventsMiddleware>()` and not `UseActionEvents()`.
- **Errors are not shown as notifications.** A call refused by authorization or validation raises a notification toast only over HTTP. Pages show errors from the response, which works in every mode.
- **Notifications of nested calls would be received twice**, so the notification receiver runs [for root calls only](Demo.Client/DemoMediatorExtensions.cs).

### Components running in the browser (`WebAssembly`, `Auto`)

- **Everything shipped to the browser is public and can be changed.** Handlers stay on the server, which authorizes and validates every call.
- **Actions and results have to survive serialization.** Implementations of interfaces nested in a result must be trusted explicitly, see `AddCredibleResultAssemblyOf` in [Program.cs](Demo.Client/Program.cs). Such a mistake does not show up in the `Server` mode.
- **The HTTP endpoint is authenticated by a cookie, so CSRF matters.** The cookie is `SameSite=Lax` (the ASP.NET Core default), which keeps it out of cross-site POST requests but not out of a followed link. Only the read-only downloads are therefore [allowed over GET](Demo.Shared/IHttpGetAllowed.cs).
- **Every call is a HTTP request,** authorization queries (`Authorize`, `IsAuthorized`) included. The demo caches the answers which depend on the identity only.

### Prerendering and `Auto`

- **Services used by components must be registered in both hosts.** The shared UI middlewares are added by `AddDemoUiMediatorFeatures()` on both sides.
- **Location changing handlers do not work while prerendering,** so cancellation on navigation starts after the first interactive render.
- **Data loaded while prerendering are requested again** unless persisted. The ticket list uses `[PersistentState]`, the other pages load twice.

## End-to-end tests

[`tests/Demo.PlaywrightTests`](../tests/Demo.PlaywrightTests) drives the running demo in a browser, and CI runs it for all four modes. Start the demo, then tell the tests which mode it runs in:

```powershell
$env:E2E__RenderMode = 'WebAssembly'; $env:E2E__Prerender = 'true'; dotnet run --project tests/Demo.PlaywrightTests
```

`E2E__BaseUrl` defaults to `http://localhost:5000`. The project is not part of `dotnet test`.
