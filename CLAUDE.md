# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

Pipaslot.Mediator implements the Mediator pattern with an ASP.NET Core-style middleware pipeline. Its distinguishing feature over other mediator libraries is that the exact same action/handler code can run **in-process** or be transported **over HTTP** (designed for Blazor WASM client/server apps): a client-side `IMediator` sends an action, `Pipaslot.Mediator.Http` serializes/transports it, and the server executes the real handler and returns the result through the same pipeline abstractions.

NuGet packages published from this repo:
- `Pipaslot.Mediator` — core in-process mediator, middleware pipeline, authorization, notifications.
- `Pipaslot.Mediator.Http` — HTTP transport (client `HttpClientExecutionMiddleware` + server `MediatorMiddleware`), JSON contract serialization.

## Build & test commands

```bash
dotnet build Pipaslot.Mediator.slnx             # build everything (multi-targets net6.0–net10.0 for the core/Http libs)
dotnet test tests/Pipaslot.Mediator.Tests                       # core library tests (xUnit + NSubstitute)
dotnet test tests/Pipaslot.Mediator.Http.Tests                   # HTTP transport / serialization tests
dotnet test --filter "FullyQualifiedName~RuleSet_OperatorTests"  # run a single test class
dotnet test --filter "DisplayName~SomeTestMethodName"            # run a single test method
```

- `tests/Pipaslot.Mediator.Tests/ValidActions/` holds well-formed action/handler fixtures shared by both test projects (`Pipaslot.Mediator.Http.Tests` reaches it via its `ProjectReference` to `Pipaslot.Mediator.Tests`). It's a folder, not a separate assembly, so `AddActionsFromAssemblyOf<T>()`/`AddHandlersFromAssemblyOf<T>()` on any type in it now scans the **whole** `Pipaslot.Mediator.Tests` assembly, not just this folder — a test that needs exactly (and only) these fixtures registered must use explicit `AddActions([...])`/`AddHandlers([...])` instead (see `HandlerExistenceCheckerTests.Verify_RegisteredAssemblyWithValidActions_DoesNotThrowExceptions`), or it'll incidentally pick up unrelated handler fixtures from elsewhere in the project that aren't constructible outside their own test's manual DI wiring.
- `tests/Pipaslot.Mediator.Tests.InvalidActions` stays a **separate project**, this one's value depends on being a real, physically separate assembly that is guaranteed to contain zero handlers (see `HandlerExistenceCheckerTests`, which does a real `AddHandlersFromAssemblyOf<T>()` scan against it to verify "no handler found" detection). Don't "fix" it by adding a handler.
- Both xUnit test projects need `xunit.runner.visualstudio` to be discoverable by `dotnet test` (plain VSTest CLI, unlike Rider's own test runner, needs this adapter explicitly — it's not pulled in transitively by `Microsoft.NET.Test.Sdk`/`xunit`). If `dotnet test` ever reports "A total of 1 test files matched the specified pattern." followed by zero tests run instead of a pass/fail summary, this package reference is what's missing from the `.csproj`.
- `demo/` (`Demo.Server` + `Demo.Server.Application` + `Demo.Client` + `Demo.Contracts`) is a runnable helpdesk Blazor Web App, also meant as a structure and naming template for consuming apps (see "Structure and naming" in `demo/README.md`, follow it when adding to the Demo). Use it as a reference for real usage patterns (auth, file upload, notifications, custom middlewares) rather than editing it to satisfy internal library changes. `demo/README.md` compares the render modes; update it when their behavior changes.
- `tests/Demo.Server.Tests` (xUnit) runs the real `Demo.Server` configuration in a `WebApplicationFactory<Program>` and calls it through `AddDemoMediatorClient`, the client configuration shared with `Demo.Client` and the Playwright tests. It is a part of `dotnet test` but not of the coverage, it measures the Demo. Use it for what the Demo's configuration decides (registrations, pipeline shape, CSRF, round trip of its contracts), keep library behavior in `Pipaslot.Mediator.Http.Tests` and what needs a browser or a render mode in Playwright. Unlike the library tests, its folders and namespaces mirror `Demo.Server` (an `Application/` prefix for `Demo.Server.Application` types such as `Application/Handlers/Tickets/<Handler>Tests` and `Application/MediatorMiddlewares/<Middleware>Tests`, a `Client/` prefix for `Demo.Client` types), with shared setup in `TestInfrastructure/`, the layout a consuming app would use for its own handler tests.
- `tests/Demo.PlaywrightTests` (TUnit + Playwright) tests the running Demo, `.github/workflows/demo-e2e.yml` does so for every render mode. It is not part of `dotnet test` or coverage. Run `dotnet run --project demo/Demo.Server --launch-profile <server|wasm|wasm-noprerender|auto>`, then `dotnet run --project tests/Demo.PlaywrightTests` with matching `E2E__RenderMode` and `E2E__Prerender` environment variables.
- `benchmarks/Pipaslot.Mediator.Benchmarks` uses BenchmarkDotNet; results are checked into `benchmarks/Pipaslot.Mediator.Benchmarks/Report/results/*.md`. Only re-run/regenerate these when explicitly asked.

### Code coverage

Both test projects already reference `coverlet.collector` (in-box, no install needed). To produce an HTML coverage report for `Pipaslot.Mediator` and `Pipaslot.Mediator.Http`:

```bash
dotnet test tests/Pipaslot.Mediator.Tests --collect:"XPlat Code Coverage" --results-directory TestResults/Mediator
dotnet test tests/Pipaslot.Mediator.Http.Tests --collect:"XPlat Code Coverage" --results-directory TestResults/Http
dotnet test tests/Pipaslot.Mediator.Analyzers.Tests --collect:"XPlat Code Coverage" --results-directory TestResults/Analyzers

dotnet tool install -g dotnet-reportgenerator-globaltool   # one-time, skip if already installed
reportgenerator -reports:"TestResults/Mediator/**/coverage.cobertura.xml;TestResults/Http/**/coverage.cobertura.xml" -targetdir:TestResults/CoverageReport -reporttypes:Html
```

Open `TestResults/CoverageReport/index.html`. `TestResults/` is a generated artifact directory, not checked in — re-run the commands above rather than expecting a stale report to exist.

### Test-writing conventions

- **Pair every one-directional wire-format test with a round-trip test.** A test that only serializes and asserts an exact JSON string (or only deserializes a hand-written JSON string) verifies just that one direction — it gives no signal about whether the other direction (`Read` vs `Write`) still works for that same payload shape. Keep exact-string assertions where the wire format itself is the contract under test, but add a companion round-trip test for the same shape whenever one doesn't already exist.
- **Check for existing coverage before adding a test.** Test classes are organized by scenario/trigger condition, not by which unit of work introduced the assertion — a class whose doc comment says "new API only" or "not covered elsewhere" is a claim about the state *when that comment was written*, not a guarantee. Before adding a new test for behavior that might already be exercised, search for an existing test with the same setup/trigger and extend it instead of adding a parallel one elsewhere; two tests asserting the same trigger condition from two different files is a sign the search was skipped.
- **`Pipaslot.Mediator.Http.Tests` reuses `Pipaslot.Mediator.Tests`'s `Factory` for setup that isn't Http-specific** (currently just `Factory.CreateServiceProvider`), via a `ProjectReference` plus `InternalsVisibleTo` on `Pipaslot.Mediator.Tests.csproj`, rather than a separate `Tests.Common` project. Add new shared test setup helpers to `Pipaslot.Mediator.Tests`'s `Factory` and call them from Http's `Factory` (see `CreateMediator`) instead of duplicating them — reserve a `Tests.Common` project for if the shared surface grows enough that a one-way dependency between the two test projects stops making sense.
- **Use `E2E/Fixtures/MediatorTestHost` in `Pipaslot.Mediator.Http.Tests` for anything that depends on client and server agreeing** (serialization round trip, credible types, multipart, status codes as the client sees them). It runs the real `UseMediator()` in an in-memory `TestServer` and a real `AddMediatorClient` against it, so it catches configuration mismatches that the `FakeContext`/fake `HttpMessageHandler` tests cannot. Keep the fake-based tests for single-side unit behavior. Transport scenarios go to `E2E/Transport/`, one class per trigger.
- **`Factory` never registers actions/handlers by assembly-wide scan** (no `AddActionsFromAssembly(Assembly)`/`AddHandlersFromAssembly(Assembly)` self-scan). Every test passes `Factory.CreateCustomMediator`/`CreateConfiguredMediatorWithLogger` a `setup` that explicitly lists exactly the handler types (and, for HTTP/`ReflectionCache`-relevant tests, action types) it dispatches to — nothing more. Before registering a handler for an action, check whether the middleware in front of it actually calls `next(context)` — a middleware that doesn't (a terminal validator/blocker fixture) means the handler is never reached, and it should not be registered at all.
- **One assertion per test where a failure has a distinct meaning; multiple assertions where they form one indivisible contract.** E.g. three separate tests each asserting one property of a success result are fine if any one of them could fail for an unrelated reason; asserting `Success` and `GetErrorMessage()` together is fine when they're two facets of the same failure outcome being verified at once.
- **Separate Arrange/Act/Assert with a blank line** in new or edited tests. Don't do a dedicated pass over old tests just to add the blank lines — unify incrementally, whenever you're already editing a test for another reason.

### Where a test belongs

Three levels, one mechanical rule. Grep the test for `Dispatch(` / `Execute(`:

| Level | Rule | Folder | Class name |
|---|---|---|---|
| Unit | SUT is one production type; no DI container | mirrors the production namespace | `<Type>Tests` / `<Type>_<Aspect>Tests` |
| Wiring | Builds a container but never dispatches; SUT is the configuration result (pipeline shape, registration errors) | mirrors the production namespace of the wiring type (`Configuration/`, `Services/`) | `<Type>_<Aspect>Tests` |
| E2E | Calls `IMediator.Dispatch`/`Execute`/`*Unhandled` on a real container | `E2E/<theme>/` | `<Scenario>Tests` |

- **Every test class ends with `Tests`.** The file name and the class name must match exactly.
- **Test methods are named `Method_Condition_ExpectedOutcome`.**
- **Nested fixtures inside a test class are `private`.** The moment a second class needs one, move it to
  `E2E/Fixtures/` — never widen the visibility of a nested class to share it. A test that reaches into another
  test class's nested type couples two files that look independent.
- **`Tests.InvalidActions` holds only actions without handlers.** Middlewares and helpers belong to the test
  project that uses them.
- **Assert the exception type plus its key data, not the whole formatted message.** Comparing against
  `SomeException.Create(...).Message` makes the test reimplement the production code it is checking.
- **A test class doc comment states the trigger condition and how it differs from neighbouring test classes.**
  It must not narrate history ("before unit 4…", "introduced in version X") — that belongs in the PR, whose
  title ends up in the GitHub Release notes.
- **Static state in `Tests.ValidActions` fixtures is reset in the test class constructor**, never inline inside a
  test method. Classes sharing the same static fixture must share an xUnit `[Collection]`.

## Architecture

### The pipeline model

Every call into the mediator flows through `Mediator.Dispatch`/`Execute` (`src/Pipaslot.Mediator/Mediator.cs`), which builds a per-action pipeline of `IMediatorMiddleware` and runs it as a chain of `Next` delegates (`MiddlewareDelegate`) — same shape as ASP.NET Core's `RequestDelegate` pipeline. Key pieces:

- **`IMediatorAction` / `IMediatorAction<TResult>`** (`Abstractions/`) are the true root markers the pipeline dispatches on. `IMessage` (no result) and `IRequest<TResponse>` (with result) are the public-facing marker interfaces apps implement on their action DTOs.
- **`IMediatorHandler<TAction>` / `IMediatorHandler<TAction, TResult>`** is what a handler implements for a given action type. Registered via `MediatorConfigurator.AddHandlers*` and resolved by DI at pipeline execution time.
- **`MediatorConfigurator`** (`Configuration/`) is the single place middleware pipelines are assembled: global middlewares via `Use<T>`/`UseWhen`, and fully separate named pipelines via `AddPipeline(condition, ...)` for a subset of action types (only one pipeline may match a given action — `MediatorException.TooManyPipelines` otherwise).
- **`HandlerExecutionMiddleware`** (implements `IExecutionMiddleware`) is always the terminal middleware unless a custom `IExecutionMiddleware` is registered instead — this is how `Pipaslot.Mediator.Http`'s client swaps handler execution for an HTTP call (`HttpClientExecutionMiddleware` is registered as the `IExecutionMiddleware`, see `AddMediatorClient`).
- **`MediatorContext`** carries the action, accumulated `Results`, `ExecutionStatus`, and an `IFeatureCollection` (ASP.NET Core-style extensible per-request feature bag, see `Middlewares/Features/`) through the whole pipeline.
- Nested mediator calls (a handler calling `IMediator` again for another action) get an extra `NotificationPropagationMiddleware` automatically inserted so results/notifications bubble back to the parent context — see the "Nested calls" sequence diagram in `docs/wiki/5.-Mediator-API.md` and `MediatorContextAccessor.Push`.
- **Design principle: nested calls must not touch the shared `HttpContext`.** Only the root context (applied centrally from `Pipaslot.Mediator.Http.MediatorMiddleware` after the pipeline finishes) may write to `HttpContext`

### Registration entry points

- `services.AddMediator(...)` (`src/Pipaslot.Mediator/ServiceCollectionExtensions.cs`) — pure in-process setup, returns `IMediatorConfigurator` for further `.Use()`/`.AddPipeline()`/`.AddHandlersFromAssembly()` calls.
- `services.AddMediatorServer(...)` / `services.AddMediatorClient(...)` (`src/Pipaslot.Mediator.Http/ServiceCollectionExtensions.cs`) — HTTP-flavored setup layered on top of `AddMediator`, adding contract serialization, credible-type providers (anti-deserialization-attack allowlists, see `Configuration/ICredibleProvider.cs`), and the URL formatter used to keep client/server action routing in sync.
- On the server, incoming HTTP requests are intercepted by `MediatorMiddleware` (ASP.NET Core middleware, registered via `app.UseMediator()` from `ApplicationBuilderExtensions`) at a single configurable endpoint (`ServerMediatorOptions.Endpoint`), which deserializes the action, dispatches it through the normal `IMediator`, and writes back the serialized `IMediatorResponse`.

### Authorization (`src/Pipaslot.Mediator/Authorization/`)

A declarative rule/policy engine independent of ASP.NET Core's authorization system, evaluated by `AuthorizationMiddleware` inside the pipeline (registered automatically) before the handler runs:
- `IPolicy` → `Policy` (AND/OR combinator, supports `&`/`|` operators) and `IdentityPolicy` are composed by handlers implementing `IHandlerAuthorization`/`IHandlerAuthorizationAsync`.
- `Rule`/`RuleSet`/`RuleOutcome` capture the resolved pass/fail tree, which `Authorization/Formatting/` (`INodeFormatter`, `DefaultNodeFormatter`) can render into a human-readable explanation — useful for surfacing *why* an authorization check failed.
- Attributes (`AnonymousPolicyAttribute`, `AuthenticatedPolicyAttribute`, `RolePolicyAttribute`) provide the common cases without hand-writing an `IHandlerAuthorization`.

### Notifications (`src/Pipaslot.Mediator/Notifications/`)

A pub/sub side channel layered on the same pipeline: handlers can raise `Notification`s that propagate up through nested mediator calls (`NotificationPropagationMiddleware`) to an `INotificationReceiver`/`INotificationProvider` that outer code (e.g., a Blazor component subscribing via `IMediatorContextAccessor`) can observe without changing the handler's return type.

### Serialization (`src/Pipaslot.Mediator.Http/Serialization/`)

`Serialization/JsonContractSerializer` is the current (System.Text.Json-based) wire format; converters under `Serialization/Converters/` handle polymorphic interface-typed properties (`InterfaceConverter`) and binary stream payloads embedded in JSON responses (`StreamExtractingConverter`, used for file download/upload scenarios in the Demo). Do not confuse this with the credible-type allowlist (`ICredibleProvider`) — serialization shape and deserialization *trust* are separate concerns.

### Multi-targeting

`Pipaslot.Mediator` and `Pipaslot.Mediator.Http` multi-target `net6.0` through `net10.0` (set in `src/Directory.Build.props`, shared by the projects under `src/`) because they're published to NuGet for consumers on older TFMs; test/benchmark/demo projects target `net10.0` only. When editing the core libraries, keep API usage compatible across that whole range (per-TFM `PackageReference` blocks already pin `Microsoft.Extensions.DependencyInjection.Abstractions` to the matching version).

Because tests only run on `net10.0`, a `#if <TFM>` conditional compilation block (e.g. `MediatorContext.CreateGuid`'s `#if NET9_0_OR_GREATER`) only gets test coverage for whichever branch `net10.0` selects — the other branch compiles but is never exercised by `dotnet test`. This is a deliberate CI-time tradeoff (multi-targeting the test projects would multiply CI duration ~5x), not an oversight. When adding a new `#if TFM` block, prefer branches that only swap the underlying API call for an equivalent result (as `CreateGuid` does) over branches with diverging behavior — diverging behavior in an untested branch is a correctness risk this setup can't catch.

## Code comments

- **Never cite a planning/analysis document (see the `docs/todos/` rule under [Documentation](#documentation)) in a code comment, XML doc, or commit-adjacent annotation.**
- Instead, write the comment so it stands on its own: state the business rule, invariant, or constraint the code enforces, not which document or unit of work introduced it. E.g. prefer "does not create a `Notification` — recorded exceptions must not leak into client-facing `Results`" over "see 1.3 Unit 3 — per the design doc, `AddException` must not touch `Results`".

## XML documentation on the public API

The `<summary>`/`<remarks>`/`<example>` blocks on the core public types are a **deliberate delivery channel, not decoration**: `GenerateDocumentationFile` ships `Pipaslot.Mediator.xml` inside the NuGet package, so this is the only documentation an AI coding agent (or IntelliSense user) in a consumer project has without fetching anything. Every fact placed here reaches a team that has never opened the wiki.

- **The overlap with `docs/wiki/` is intentional — do not "deduplicate" it.** The two channels have different audiences and different failure modes: the wiki explains a topic end-to-end for someone reading it deliberately; the XML doc answers "what is this and am I using it right?" for someone who has only the type in front of them. A future pass that trims a `<remarks>` because "the wiki already says this" removes the copy that actually travels with the package.
- **`<remarks>` carries "when to use it / what to use instead", not a restatement of the signature.** Reserve `<see cref=""/>` for the alternative a reader should consider, so every type with a "use X instead" path names it. Where the library's naming collides with MediatR (`IRequest`, `IMessage`, `IRequestHandler`, `IMessageHandler`, `IMediator`'s methods), say explicitly how the contract differs — a wrong assumption there is the single most likely mistake in a consumer project.
- **Never replace these with `<inheritdoc/>`.** The C# compiler copies the tag into the shipped `.xml` verbatim instead of expanding it; resolution happens in the consumer's IDE. A member documented only by `<inheritdoc/>` ships with zero words for an agent reading the package. It is fine for a class restating a member it implements, and for repeated `<param>` text via `path="/summary"`.
- **Priority set** (the types worth this investment, in the order a reader trips over them): `IMediatorAction`/`IMediatorHandler` and their `IRequest`/`IMessage`/`IRequestHandler`/`IMessageHandler` naming layer, `IMediator`'s four entry points, `IMediatorExceptionHandler`/`IMediatorExceptionContext`, `IMediatorMiddleware`/`IExecutionMiddleware`/`MediatorContext`, `ICredibleProvider` and its options, `Use`/`UseWhen`/`AddPipeline`, then authorization (`IHandlerAuthorization`, `Policy`, `RuleSet`) and the exception types. Contract detail belongs on the root (`IMediatorAction`/`IMediatorHandler`); the naming layer above it says only that it *is* a naming layer, since the mediator dispatches on the roots and consumers may define their own `ICommand`/`IQuery`.
- **CS1591 (missing XML comment) is active in both `Pipaslot.Mediator` and `Pipaslot.Mediator.Http` and is never suppressed** — no `NoWarn`, `#pragma warning disable`, or `.editorconfig`/globalconfig severity override. A new public member gets documented in the same change. A member about which nothing can be said beyond its name stays undocumented (a visible warning) rather than getting filler text. CS1591 remains a warning, not an error: neither CI nor the csproj files enforce it (no `-warnaserror`/`TreatWarningsAsErrors`).

## Documentation

- **Never reference or link to anything under `docs/todos/`** from outside that folder — not in code comments, XML docs, commit messages, PR descriptions, wiki pages, or this file. Everything there is a temporary planning artifact for a single unit of work; it gets deleted once that work ships, so a reference to it from anywhere else will eventually point at a file that no longer exists. `docs/wiki/` is the only permanent, maintained doc tree — link there instead (e.g. `docs/wiki/6.2.-Exception-handling.md`).
- `docs/wiki/` is the source of truth for the GitHub Wiki. **Whenever a code change affects public API surface, configuration, setup steps, middleware behavior, or any other user-facing behavior described there, update the relevant page(s) under `docs/wiki/` in the same change** — don't leave it for a follow-up. Purely internal refactors with no observable behavior change don't need a wiki update.
- **Use the `wiki-page` skill whenever you read or edit a page under `docs/wiki/`.** It holds the page-structure conventions and how to read a page without pulling the whole file into context.
- **Do the wiki edit as the last step of the task**, after the code and tests are done. The pages are 3-25 KB each; pulling them into context mid-implementation costs you room you still need for the code.
- **Release notes are GitHub Releases, written at release time — there is no changelog file to update in a change.** The PR title is the entry GitHub lists in the generated notes, so make it a Conventional Commits type prefix (`feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`…, `!` for breaking, e.g. `feat!:`) plus one terse English sentence a package consumer understands: what changed, not why or how. Anything a reader needs beyond the one-liner belongs on the relevant `docs/wiki/` page, updated in the same change. See [CONTRIBUTING.md](CONTRIBUTING.md#release-notes).
- **A breaking change also adds its migration step to `docs/wiki/Migration-guide.md`** in the same change, under the section of the upcoming major version (create it if missing). Don't invent the version from scratch — it is the next major after the latest release tag.
- `docs/archive/Release-notes-and-breaking-changes.md` is the frozen changelog up to 9.1.0. Don't extend it.
