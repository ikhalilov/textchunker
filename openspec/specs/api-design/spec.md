# api-design Specification

## Purpose

Defines the public HTTP contract for the TextChunker API: versioned routing, RFC 7807 error responses, semantic API-key protection, request validation, file-upload restrictions, and interactive documentation.

## Requirements

### Requirement: Versioned API surface

The system SHALL expose all public HTTP endpoints under the `/api/v1` prefix.

#### Scenario: Versioned health endpoint

- **WHEN** a client sends `GET /api/v1/health`
- **THEN** the API responds with `200 OK` and a JSON body containing `status` and `version`

### Requirement: Semantic API-key protection

When the `TEXTCHUNKER_EMBEDDING_API_KEY` environment variable is set, the system SHALL require a
matching `X-API-Key` header for semantic requests to `/api/v1/chunk`, `/api/v1/chunk/file`, and
`/api/v1/chunk/stream`. When the variable is not set, the system SHALL NOT require `X-API-Key`.

#### Scenario: Missing key is rejected

- **GIVEN** `TEXTCHUNKER_EMBEDDING_API_KEY` is set
- **WHEN** a client sends a semantic request to `/api/v1/chunk` without `X-API-Key`
- **THEN** the API responds with `401 Unauthorized` and an `application/problem+json` body

#### Scenario: Matching key is accepted

- **GIVEN** `TEXTCHUNKER_EMBEDDING_API_KEY` is set
- **WHEN** a client sends a semantic request to `/api/v1/chunk` with the matching `X-API-Key`
- **THEN** the API processes the request normally

#### Scenario: No configured key means no authentication

- **GIVEN** `TEXTCHUNKER_EMBEDDING_API_KEY` is not set
- **WHEN** a client sends a semantic request to `/api/v1/chunk`
- **THEN** the API processes the request without requiring `X-API-Key`

### Requirement: Consistent semantic authentication

The system SHALL enforce semantic API-key protection consistently across all semantic endpoints
through a single reusable mechanism.

#### Scenario: Missing key is rejected on every semantic endpoint

- **GIVEN** `TEXTCHUNKER_EMBEDDING_API_KEY` is set
- **WHEN** a client sends a semantic request to `/api/v1/chunk`, `/api/v1/chunk/file`, or
  `/api/v1/chunk/stream` without `X-API-Key`
- **THEN** each endpoint responds with `401 Unauthorized` and an `application/problem+json` body

### Requirement: Maintainable endpoint implementation

Cross-cutting endpoint concerns (authentication, logging, and route prefixes) SHALL be implemented
once and reused across handlers rather than duplicated in each endpoint.

#### Scenario: Route prefix is defined once

- **WHEN** an endpoint is added to the current API version
- **THEN** it is registered under one shared `/api/v1` route group

### Requirement: Interactive documentation covers versioned routes

The system SHALL publish an OpenAPI document at `/openapi/v1.json` and a Scalar UI at `/scalar`.
The document SHALL include the `/api/v1/...` routes.

#### Scenario: OpenAPI document lists versioned routes

- **WHEN** a client requests `/openapi/v1.json`
- **THEN** the document contains the versioned routes

### Requirement: RFC 7807 error responses

The system SHALL return errors as `application/problem+json` with at least `status`, `title`, and
`detail` fields.

#### Scenario: Invalid request returns ProblemDetails

- **WHEN** a client sends an invalid chunk request
- **THEN** the API responds with a 4xx status and an `application/problem+json` body

### Requirement: File upload restrictions

The system SHALL accept only `.txt`, `.md`, and `.markdown` files on the file upload endpoint and
SHALL reject other extensions with `415 Unsupported Media Type`.

#### Scenario: Unsupported extension is rejected

- **WHEN** a client uploads a file with an unsupported extension to `/api/v1/chunk/file`
- **THEN** the API responds with `415 Unsupported Media Type`

### Requirement: Centralized service registration

All application services of the API — chunking options binding, tokenizer cache, chunking engine,
semantic API-key filter, problem details, and OpenAPI documentation — SHALL be registered
through the single `ServiceExtensions.AddApiServices` extension method of the
`TextChunker.Api.Extensions` namespace, rather than through individual registrations in the
host startup code.

#### Scenario: Program.cs holds only host configuration and endpoint mapping

- **WHEN** `src/TextChunker.Api/Program.cs` is inspected
- **THEN** it contains exactly one service registration call (`AddApiServices`) and no individual
  `AddOptions`/`AddSingleton`/`AddProblemDetails`/`AddApiDocs` calls

### Requirement: Extension helpers live in a single folder

All extension helper classes (`*Extensions`) of the `TextChunker.Api` project SHALL be located
in the `src/TextChunker.Api/Extensions/` folder with the namespace `TextChunker.Api.Extensions`.

#### Scenario: A new helper extension is added

- **WHEN** an extension helper class is added to `TextChunker.Api`
- **THEN** its source file is located in `src/TextChunker.Api/Extensions/`

### Requirement: API host project layout

The `TextChunker.Api` project SHALL keep five dedicated source folders, each
owning one concern: `Contracts/` — HTTP wire types (request/response and
multipart payloads that feed the OpenAPI schema); `Extensions/` — static
extension helpers; `Options/` — host configuration POCOs bound from
`IConfiguration`; `Services/` — DI services, internal per-request state records,
and API-specific exceptions; `Endpoints/` — endpoint classes that implement
`IEndpoint` and own their route mapping.

#### Scenario: Host configuration type

- **WHEN** a new type bound from `IConfiguration` is added to `TextChunker.Api`
- **THEN** it is located in `src/TextChunker.Api/Options/`, carries the
  `*Options` suffix, and its namespace is `TextChunker.Api.Options`

#### Scenario: Wire contract

- **WHEN** a new HTTP request or response shape is added to `TextChunker.Api`
- **THEN** it is located in `src/TextChunker.Api/Contracts/`, and existing
  wire contract JSON property names are not changed

#### Scenario: Internal service state

- **WHEN** a per-request record describing service state is added (e.g. a
  session or result holder)
- **THEN** it is located in `src/TextChunker.Api/Services/` and does not feed
  the OpenAPI schema

#### Scenario: Endpoint class

- **WHEN** a new HTTP endpoint is added to `TextChunker.Api`
- **THEN** it is located in `src/TextChunker.Api/Endpoints/` and implements the
  `IEndpoint` interface

### Requirement: Endpoint classes implement IEndpoint

Each HTTP endpoint of the `TextChunker.Api` project SHALL be defined as its own
class in `src/TextChunker.Api/Endpoints/` that implements the `IEndpoint`
interface, exposing the endpoint's route mapping through a static `Map` method.

#### Scenario: New endpoint is an IEndpoint class

- **WHEN** a new endpoint is added to the API
- **THEN** it is defined as a class in `src/TextChunker.Api/Endpoints/` that
  implements `IEndpoint` with a static `Map` method

### Requirement: Endpoint registration through a single extension method

All endpoint registration of the API SHALL be performed through the single
`EndpointMapperExtensions` extension method of the `TextChunker.Api.Extensions`
namespace, which discovers `IEndpoint` implementations in the assembly and maps
each onto the shared route group, rather than through individual endpoint
registrations in the host startup code.

#### Scenario: Program.cs holds no inline endpoint definitions

- **WHEN** `src/TextChunker.Api/Program.cs` is inspected
- **THEN** it contains no inline `MapGet`/`MapPost` endpoint definitions and
  delegates endpoint registration to the `EndpointMapperExtensions` method

#### Scenario: Endpoints are discovered by reflection

- **WHEN** the API host registers endpoints
- **THEN** every non-abstract `IEndpoint` implementation in the assembly is
  discovered and mapped, and the set of public routes is unchanged

### Requirement: No models or entities folders

The `TextChunker.Api` project SHALL NOT introduce `Models/` or `Entities/`
folders for wire contracts or domain types. Wire contracts live in
`Contracts/`; domain types live in `TextChunker.Abstractions` and
`TextChunker.Common`.

#### Scenario: Proposed new models folder

- **WHEN** a new API type that crosses the HTTP boundary is being placed
- **THEN** it lands in `Contracts/`, and a `Models/` or `Entities/` folder
  is not created in `src/TextChunker.Api/`
