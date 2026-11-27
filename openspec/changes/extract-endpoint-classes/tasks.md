# Tasks

## 1. Endpoint classes (reference endpoints)

- [ ] 1.1 Create `Endpoints/HealthEndpoint.cs`, `Endpoints/TokenizersEndpoint.cs`, and
  `Endpoints/StrategiesEndpoint.cs`, moving the `/health`, `/tokenizers`, and `/strategies`
  definitions verbatim from `Program.cs` into static `Map` methods that implement `IEndpoint`
  (namespace `TextChunker.Api.Endpoints`). Verify: all three files exist, each implements
  `IEndpoint`, and `dotnet build TextChunker.slnx --no-restore` succeeds.

- [ ] 1.2 Create `Endpoints/ChunkEndpoint.cs`, `Endpoints/ChunkFileEndpoint.cs`, and
  `Endpoints/ChunkStreamEndpoint.cs`, moving the `/chunk`, `/chunk/file`, and `/chunk/stream`
  definitions verbatim from `Program.cs` into static `Map` methods implementing `IEndpoint`,
  preserving their DI parameters (`ChunkingEngine`, `IOptionsMonitor<ApiOptions>`, `HttpContext`,
  `IFormFile?`, `[FromForm] FileChunkForm?`) and the `SemanticApiKeyFilter` filter; keep the
  `ILogger<Program>` injection to preserve the log category. Verify: all three files exist, each
  implements `IEndpoint`, and `dotnet build TextChunker.slnx --no-restore` succeeds.

## 2. Endpoint registration

- [ ] 2.1 Implement `MapEndpoints` in `Extensions/EndpointMapperExtensions.cs`: discover all
  non-abstract, non-interface `IEndpoint` implementations in the assembly via
  `Assembly.GetTypes()`, resolve each endpoint's static `Map` on the concrete type, and invoke it
  on the route builder. Verify: the method compiles and `dotnet build TextChunker.slnx
  --no-restore` succeeds.

## 3. Host startup

- [ ] 3.1 Update `Program.cs` to remove the six inline `MapGet`/`MapPost` endpoint definitions and
  replace them with a single `api.MapEndpoints()` call. Verify: `Program.cs` contains no inline
  endpoint definitions and `dotnet build TextChunker.slnx --no-restore` succeeds.

## 4. Verification

- [ ] 4.1 Run the full test suite: `dotnet test TextChunker.slnx --no-restore` (llama.cpp at
  `http://127.0.0.1:9932` required for the API tests). Verify: all tests pass, including the API
  endpoint tests for `/health`, `/tokenizers`, `/strategies`, `/chunk`, `/chunk/file`, and
  `/chunk/stream`.

- [ ] 4.2 Verify the OpenAPI document's set of public routes is unchanged. Verify: with the API
  running, `GET /openapi/v1.json` lists exactly the six routes `/api/v1/health`,
  `/api/v1/tokenizers`, `/api/v1/strategies`, `/api/v1/chunk`, `/api/v1/chunk/file`, and
  `/api/v1/chunk/stream` with their original request/response shapes (path order may differ).

## Workflow follow-up

- Archive the change after implementation is complete and the user confirms.
- Verify the archived result.
