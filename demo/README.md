# Mediator Helpdesk demo

A small helpdesk built as a Blazor Web App. Customers create tickets with attachments and comment on them, agents assign and close them. The pages and the mediator actions are written once and run in every interactive render mode; which one is used is a matter of configuration.

| Project | Content |
|---|---|
| `Demo.Contracts` | actions (commands and queries) and the DTOs they carry |
| `Demo.Client` | pages, components and UI mediator middlewares, `AddMediatorClient` |
| `Demo.Server.Application` | everything behind `IMediator`: the mediator pipeline, handlers and the services they call. No ASP.NET Core or Blazor, all `internal`, public are only its registrations |
| `Demo.Server` | the web host: `Program.cs`, HTTP pipeline, cookies and the identity of a circuit, server-only components. No business logic, reaches the application through `IMediator` |

## Run it

```bash
dotnet run --project demo/Demo.Server --launch-profile wasm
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

- **There is no current `HttpContext` inside a circuit.** The accessor registered by `AddMediatorServer` reads the user from it, so the demo replaces `IClaimPrincipalAccessor` by [CircuitClaimPrincipalAccessor](Demo.Server/Identity/CircuitClaimPrincipalAccessor.cs).
- **The user of a circuit does not change with the cookie.** Signing in and out are static pages which reload the application, but other tabs keep their circuits. Signing out therefore revokes the session on the server ([UserSessionStore](Demo.Server/Identity/UserSessionStore.cs)). The cookie of a revoked session is rejected, and [SessionRevalidatingAuthenticationStateProvider](Demo.Server/Identity/SessionRevalidatingAuthenticationStateProvider.cs) drops the identity of a running circuit within 10 seconds.
- **Navigation cancels root queries only.** A nested query runs inside a command, which must not be stopped halfway by leaving the page. On the server, nested calls share the circuit with the page, so the [navigation middleware](Demo.Client/DemoMediatorExtensions.cs) skips them.
- **There is no HTTP boundary between the UI and the handlers.** `UseAuthorization()` therefore runs for every call. `UseDirectHttpCallProtection()` would guard the HTTP endpoint only, a component on the server could still call such an action. The demo therefore has no internal actions: every action is called by the user and authorized as such. Logic which runs without a user (sending e-mails, calling the vendor) is a service called by the handlers, e.g. [ICustomerNotifier](Demo.Server.Application/Services/Tickets/ICustomerNotifier.cs). A service is not an action, so it can not be called over HTTP. It checks no permissions either, so a component must not call it directly: handlers and services are `internal` in `Demo.Server.Application`, and a component of the host injecting one does not compile.
- **Scoped services live as long as the circuit** and are shared by all its mediator calls.
- **UI middlewares must keep their state per scope**, a singleton is shared by all users. This is why the demo registers `Use<ActionEventsMiddleware>()` and not `UseActionEvents()`.
- **Errors are not shown as notifications.** A call refused by authorization or validation raises a notification toast only over HTTP. Pages show errors from the response, which works in every mode. Forms ([MediatorForm](Demo.Client/Components/MediatorForm.razor)) do it for you. Success is the other way round: [SuccessNotificationMiddleware](Demo.Server.Application/MediatorMiddlewares/SuccessNotificationMiddleware.cs) adds a generic notification to every root command which did not report its own, and the receiver shows it in every mode.
- **An unhandled call throws the original exception.** In-process, `DispatchUnhandled`/`ExecuteUnhandled` rethrow the exception of the handler with its internal text, over HTTP the client throws one with the generic message. A page catching it must never show its message. Escalating a ticket ([TicketDetailPage](Demo.Client/Modules/Tickets/Pages/TicketDetailPage.razor)) shows the pattern: the vendor's helpdesk fails for a ticket with "outage" in its title, the page logs the exception and shows its own text, and the warning the handler added before the failure is shown in every mode.

### Components running in the browser (`WebAssembly`, `Auto`)

- **Everything shipped to the browser is public and can be changed.** Handlers stay on the server, which authorizes and validates every call.
- **Actions and results have to survive serialization.** Implementations of interfaces nested in a result must be trusted explicitly, see `AddCredibleResultAssemblyOf` in `AddDemoMediatorClient` ([DemoMediatorExtensions.cs](Demo.Client/DemoMediatorExtensions.cs)). Such a mistake does not show up in the `Server` mode.
- **The HTTP endpoint is authenticated by a cookie, so CSRF matters.** The cookie is `SameSite=Lax` (the ASP.NET Core default), which keeps it out of cross-site POST requests but not out of a followed link. Only the read-only downloads are therefore [allowed over GET](Demo.Contracts/IHttpGetAllowed.cs), and every POST must carry the mediator client header (`SendClientHeader` and `RequireClientHeader`, both on by default), which a cross-site form or a sibling subdomain can not add without a CORS preflight.
- **Every call is a HTTP request,** authorization queries (`Authorize`, `IsAuthorized`) included. The demo caches the answers which depend on the identity only.

### Prerendering and `Auto`

- **Services used by components must be registered in both hosts.** The shared UI middlewares are added by `AddDemoUiMediatorFeatures()` on both sides.
- **Location changing handlers do not work while prerendering,** so cancellation on navigation starts after the first interactive render.
- **Data loaded while prerendering are requested again** unless persisted. The ticket list uses `[PersistentState]`, the other pages load twice.

## Structure and naming

The demo is meant as a template for applications built on the mediator. Most layers are folders here, a larger application turns them into projects without renaming anything. The application layer is a project already, because the boundary it draws has to be checked by the compiler: everything behind `IMediator` is `internal`.

### Layers

| Layer | Where | Content | May depend on |
|---|---|---|---|
| Contracts | `Demo.Contracts` | commands, queries, DTOs, enums, role names. Shipped to the browser, so nothing secret and no server logic | the mediator only |
| Handlers | `Demo.Server.Application/Handlers/<Module>/` | one `internal` handler per action, plus module helpers used only by handlers (e.g. `TicketPolicies`). A thin adapter: authorizes the user, then calls services | Contracts, Services |
| Services | `Demo.Server.Application/Services/<Module>/` | `internal` services: data access (`TicketStore` in place of a database), the current user, external systems (`ICustomerNotifier`, `IVendorHelpdeskClient`), logic shared by handlers and background services (`TicketEscalationService`, used by the escalate command and by `TicketSlaWatcher`, which escalates tickets nobody took within 30 minutes), shared exceptions. Checks no permissions and knows nothing about actions or handlers | Contracts (DTOs only) |
| Mediator pipeline | `Demo.Server.Application/MediatorMiddlewares/`, `Demo.Server.Application/MediatorExceptionHandlers/` | cross-cutting behavior of every call: authorization, validation, audit, error translation | everything above |
| UI | `Demo.Client/Modules/<Module>/{Pages,Components}/`; shared `Layout/`, `Components/`, `MediatorMiddlewares/` | pages and components; they talk to the server only through `IMediator` and Contracts | Contracts |
| Host | `Demo.Server` (`Program.cs`, `Identity/`, `Components/`) | registrations, the HTTP pipeline, who the user is (cookie, circuit) and the transport settings of `AddMediatorServer`. Its own pages (`Components/Pages/`: sign in, sign out, error) are static integration pages, not modules. Reaches the application layer through its registrations (`DemoApplicationExtensions`) and `IMediator` only | everything public |

The module names (`Tickets`, `Identity`) are repeated in every layer, so all code of one module is found by the same folder name. Namespaces always match folders.

### Naming

Pattern for actions: `{Domain}{Subdomain?}{Action?}{Command|Query}`. The noun comes first and the verb second, so related actions sort together.

| Kind | Suffix | Implements | Example |
|---|---|---|---|
| Query: reads, returns data, no side effects | `Query` | `IQuery<TResult>` | `TicketListQuery`, `TicketDetailQuery`, `TicketAttachmentDownloadQuery` |
| Command: changes state | `Command` | `ICommand`, or `ICommand<TResult>` when the caller needs a result such as a new id | `TicketCreateCommand`, `TicketCommentAddCommand`, `TicketCloseCommand` |
| Handler | `{Action}Handler` | `ICommandHandler<>` / `ICommandHandler<,>` / `IQueryHandler<,>` | `TicketCloseCommandHandler` |
| Data carried by an action or returned by a query | `Dto` | – | `TicketListItemDto`, `TicketDetailDto`, `TicketAttachmentUploadDto` |
| FluentValidation rules of a DTO, next to it in Contracts | `{Dto}Validator` | `AbstractValidator<>` | `TicketCreateDtoValidator` |
| Routable page | `Page` | – | `TicketListPage`, `TicketDetailPage` |
| Mediator middleware / exception handler | `Middleware` / `ExceptionHandler` | `IMediatorMiddleware` / `IMediatorExceptionHandler` | `AuditMiddleware`, `ValidationExceptionHandler` |

One type per file, and the file is named after the type. An action and its handler are never in the same file. They live in different projects, because only the action is shipped to the browser.

### Adding an action

1. `Demo.Contracts/<Module>/<Name>Command.cs` or `<Name>Query.cs`. Declare an authorization attribute, or leave it to the handler when the decision depends on data.
2. If the action carries or returns more than a primitive, add a `<Name>Dto.cs` next to it. Data of a form is a mutable DTO carried by the command, with a `[Display]` name on every field and a `<Name>DtoValidator.cs`. Its rules need no custom messages, the display name is used in them. The form validates it in the browser and `ValidationMiddleware` again on the server, both find the validator by the type.
3. `Demo.Server.Application/Handlers/<Module>/<Name>Handler.cs`, `internal`. Data access goes through Services. Handlers do not call each other, neither directly nor through `IMediator`. Logic shared by several handlers or by a background service goes to a service, which checks no permissions: the handler authorizes the user, the service does the work.
4. Call it from a page with `Mediator.Dispatch` / `Mediator.Execute`, a form through `<MediatorForm Send="..." OnSuccess="...">`. Handlers, actions and validators are registered by assembly scan (`AddDemoApplication()`, `AddActionsFromAssemblyOf`, `AddContractValidators()`), so no registration is needed. A new service is registered in `AddDemoApplicationServices()`.

## Tips

### Buttons enabled by rules sent with the data
The ticket detail and the agent queue render their action buttons from `RuleSet` properties of the result DTO (`TicketDetailDto.CanAssign`, `CanClose`, `CanEscalate`, `CanAddComment`, `TicketListItemDto.CanAssign`), so the page needs one call for the data and all its buttons. The rules of each action are defined once in `TicketPolicies` (`Assign`, `Close`, `Escalate`, `AddComment`): the query handler puts them into the DTO (serialized only with the rules that decided), the command handler returns them from `Authorize`, and the page evaluates them with an injected `IRuleSetEvaluator`, getting the same `AuthorizeRequestResponse` as from `Mediator.Authorize`. The navigation menu shows the other way, `Mediator.IsAuthorized`, for an action without any data to travel with.

## End-to-end tests

[`tests/Demo.PlaywrightTests`](../tests/Demo.PlaywrightTests) drives the running demo in a browser, and CI runs it for all four modes. Start the demo, then tell the tests which mode it runs in:

```powershell
$env:E2E__RenderMode = 'WebAssembly'; $env:E2E__Prerender = 'true'; dotnet run --project tests/Demo.PlaywrightTests
```

`E2E__BaseUrl` defaults to `http://localhost:5000`. The project is not part of `dotnet test`.
