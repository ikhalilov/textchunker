# Proposal

## Why

`Program.cs` currently contains all six HTTP endpoint definitions inline, which makes the host
startup file long and couples each endpoint's route mapping to the bootstrap code. Extracting each
endpoint into its own class (implementing a shared `IEndpoint` contract) centralizes route
registration and makes endpoints self-contained, discoverable, and easy to extend. This follows
the same "one concern per folder" principle already established for `Contracts/`, `Extensions/`,
`Options/`, and `Services/`.

## What Changes

- Move the six endpoint definitions out of `src/TextChunker.Api/Program.cs` into one class per
  endpoint under `src/TextChunker.Api/Endpoints/`, each implementing the `IEndpoint` interface
  (a static abstract `Map(IEndpointRouteBuilder)` method).
- Add endpoint registration to the `EndpointMapperExtensions` class in
  `src/TextChunker.Api/Extensions/`: discover all non-abstract `IEndpoint` implementations in the
  assembly via reflection and invoke each endpoint's `Map` on the `/api/v1` route group.
- `Program.cs` becomes host configuration plus a single call to the endpoint-mapping extension.
- The `IEndpoint` interface (already added) is used as the discovery contract.
- No HTTP wire contract or endpoint behavior changes: same routes, same request/response shapes,
  same status codes. The OpenAPI document contains the same routes (path order is not guaranteed
  because endpoints are discovered by reflection without explicit ordering).

## Capabilities

### New Capabilities

- (none)

### Modified Capabilities

- `api-design`: the "API host project layout" requirement is updated to include a fifth folder,
  `Endpoints/`, for endpoint classes. Requirements are added stating that each endpoint implements
  `IEndpoint` and is registered through `EndpointMapperExtensions` via reflection, with the set
  of public routes and endpoint behavior remaining unchanged (path order not guaranteed).

## Impact

- Affected code: `src/TextChunker.Api/` only.
  - Modified: `Program.cs`, `Extensions/EndpointMapperExtensions.cs`, `Endpoints/IEndpoint.cs`.
  - New: `Endpoints/HealthEndpoint.cs`, `Endpoints/TokenizersEndpoint.cs`,
    `Endpoints/StrategiesEndpoint.cs`, `Endpoints/ChunkEndpoint.cs`,
    `Endpoints/ChunkFileEndpoint.cs`, `Endpoints/ChunkStreamEndpoint.cs`.
- No changes to non-Api projects (`TextChunker`, `TextChunker.Common`, `TextChunker.Abstractions`).
- No changes to wire contracts (`Contracts/`): request/response JSON shapes are untouched. The
  OpenAPI document contains the same routes; its path order is not guaranteed because endpoints
  are discovered by reflection without explicit ordering.
- No new dependencies.
