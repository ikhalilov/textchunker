# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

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
