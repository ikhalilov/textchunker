# Design

## Context

`src/TextChunker.Api/Program.cs` (285 lines) defines six endpoints inline on a single
`IEndpointRouteBuilder` group (`var api = app.MapGroup("/api/v1")`):
`/health`, `/tokenizers`, `/strategies`, `/chunk`, `/chunk/file`, `/chunk/stream`. The
project already follows a one-concern-per-folder layout (`Contracts/`, `Extensions/`,
`Options/`, `Services/`) and registers services through `ServiceExtensions.AddApiServices`.
The `IEndpoint` interface and an empty `EndpointMapperExtensions` class already exist. See
`proposal.md` for motivation.

Constraints that shape this design (see `specs/api-design/spec.md` for the requirements):
- No wire-contract JSON shape may change; the set of public routes must be unchanged.
- No changes to non-Api projects; no new dependencies.
- **Decision (user):** endpoints are discovered by reflection without explicit ordering, so
  the OpenAPI document's path order is not guaranteed. The set of routes stays the same.

## Goals / Non-Goals

**Goals:**
- Each endpoint lives in its own class in `Endpoints/`, implementing `IEndpoint`.
- Endpoint registration is centralized in `EndpointMapperExtensions` and driven by
  reflection over `IEndpoint` implementations.
- `Program.cs` becomes host configuration plus one endpoint-mapping call.
- Preserve the exact HTTP behavior, log output, and the set of public routes.

**Non-Goals:**
- No change to endpoint routes, request/response types, status codes, or OpenAPI metadata.
- No change to `ChunkingEngine`, `SemanticApiKeyFilter`, or the other extension helpers.
- No introduction of a new folder beyond `Endpoints/`; no `Models/` or `Entities/` folder.
- No changes to other projects or the CLI.
- No explicit endpoint ordering (accepted that the OpenAPI path order may vary).

## Decisions

### 1. Endpoint class shape

Each endpoint is a class in `src/TextChunker.Api/Endpoints/` with namespace
`TextChunker.Api.Endpoints`. The route mapping lives in a static `Map` method, matching the
existing `IEndpoint` contract:

```csharp
public class HealthEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/health", () => Results.Ok(new HealthResponse(/* ... */)))
            .WithName("Health")
            .WithTags("Reference")
            .WithSummary("Service health")
            .WithDescription("Returns `ok` and the assembly version. Use it for health checks.")
            .Produces<HealthResponse>(StatusCodes.Status200OK);
}
```

The handler body and every `.With*`/`.Produces*`/`.Accepts*`/`.AddEndpointFilter*` call are
moved verbatim from `Program.cs`; only the enclosing context changes.

**Alternative considered:** a non-static instance method with DI. Rejected — the existing
`IEndpoint` uses a `static abstract` `Map`, and static mapping keeps DI injection identical to
the current inline handlers (parameters resolved by the framework from the request scope).

### 2. Reflection discovery without explicit ordering

`EndpointMapperExtensions` discovers all non-abstract, non-interface `IEndpoint`
implementations in the assembly and invokes each `Map` on the `/api/v1` group, in the order
`Assembly.GetTypes()` returns them:

```csharp
public static class EndpointMapperExtensions
{
    public static void MapEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var assembly = typeof(IEndpoint).Assembly;
        var types = assembly.GetTypes()
            .Where(t => typeof(IEndpoint).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface);

        foreach (var type in types)
        {
            var mapMethod = type.GetMethod("Map", BindingFlags.Public | BindingFlags.Static);
            mapMethod.Invoke(null, new object[] { endpoints });
        }
    }
}
```

No sorting by order. The `IEndpoint` interface is left exactly as written (only the static
abstract `Map` method).

**Rationale:** the user chose to rely on reflection order and accept that the OpenAPI
document's path order (and hence the document bytes) may vary. This keeps the interface
minimal and avoids an extra `Order` property or an attribute.

> **Note:** this means the OpenAPI document's path order is not guaranteed to match the previous
> registration order and may differ between builds. The set of routes, their metadata, and all
> request/response shapes remain unchanged.

### 3. Reflection on static abstract members

`Map` is a static abstract member, which is implemented by each concrete class (not dispatched
virtually). Reflection must therefore resolve the method on the **concrete type**
(`type.GetMethod("Map", ...)`), not on `IEndpoint` — invoking the interface's abstract static
method would throw. The snippet above uses the concrete type accordingly.

### 4. DI parameters and logging carry over unchanged

Each handler keeps its exact parameter list from `Program.cs` (e.g. `ChunkRequest`,
`ChunkingEngine`, `HttpContext`, `IFormFile?`, `[FromForm] FileChunkForm?`,
`IOptionsMonitor<ApiOptions>`). The `SemanticApiKeyFilter` filter is applied per endpoint as
today.

**Logging:** the `/chunk/file` and `/chunk/stream` handlers currently inject
`ILogger<Program>`. To preserve the exact log category (and avoid any observable change), the
endpoint classes keep injecting `ILogger<Program>`.

**Alternative considered:** `ILogger<ChunkFileEndpoint>` / `ILogger<ChunkStreamEndpoint>` is
the more idiomatic pattern but changes the log category string. No tests assert on the
category; this is left as an explicit choice for the reviewer. **Recommendation: keep
`ILogger<Program>`** for a behavior-identical refactor.

### 5. Assembly-version reference in `/health`

`/health` currently reads the version via `typeof(Program).Assembly`. The endpoint class is in
the same assembly, so `typeof(HealthEndpoint).Assembly` yields the same
`AssemblyInformationalVersionAttribute` value. The reference is updated to the endpoint type to
remove the coupling to `Program` (no observable change).

### 6. `Program.cs` final shape

`Program.cs` keeps: `Encoding.RegisterProvider`, the `MaxRequestBodySizeBytes` constant,
`WebApplication.CreateBuilder`, `AddApiServices`, Kestrel limits, `UseExceptionHandler()`,
`MapApiDocs()`, and `app.Run()`. The six `api.Map*` blocks are replaced by:

```csharp
var api = app.MapGroup("/api/v1");
api.MapEndpoints();
```

## Risks / Trade-offs

- **Non-deterministic reflection order → OpenAPI document path order may vary between builds**
  → Accepted by the user (no mitigation). The set of routes and all request/response shapes are
  unchanged; only the order of `paths` in the document may differ.
- **Static abstract member reflection** → Mitigation: resolve on the concrete type (see
  Decision 3); confirmed by build + tests.
- **Log category change** → Mitigation: keep `ILogger<Program>` (see Decision 4).
- **Missing `using` directives in new endpoint files** → Mitigation: add the needed usings;
  `dotnet build` catches any unresolved type.

## Migration Plan

This is a source-level refactor within `TextChunker.Api` — no deployment or data migration.
Steps correspond to `tasks.md`. Rollback is a `git revert` of the change commit (no data or
schema is affected).

## Open Questions

- (None — the ordering decision is resolved: no explicit ordering; endpoints are mapped in the
  order `Assembly.GetTypes()` returns them.)
