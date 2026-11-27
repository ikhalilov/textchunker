# api-configuration Specification

## Purpose

Defines how the TextChunker API host loads its configuration from `TEXTCHUNKER_*`
environment variables and `appsettings.json`, and the precedence between these sources.

## Requirements

### Requirement: Configuration from TEXTCHUNKER_ environment variables

The system SHALL read configuration from environment variables with the `TEXTCHUNKER_`
prefix, where double underscores (`__`) separate configuration sections
(e.g. `TEXTCHUNKER_APIDOCS__ENABLED` maps to `ApiDocs:Enabled`).

#### Scenario: Environment variable overrides appsettings.json

- **GIVEN** the environment variable `TEXTCHUNKER_CHUNKING__MAXTEXTCHARS` is set to `10`
  and `appsettings.json` contains `"MaxTextChars": 5000000`
- **WHEN** a client sends `POST /api/v1/chunk` with a text longer than 10 characters
- **THEN** the API responds with `413 Payload Too Large`

#### Scenario: Environment variable value is applied to options

- **GIVEN** the environment variable `TEXTCHUNKER_APIDOCS__TITLE` is set to `Custom Title`
- **WHEN** a client requests `GET /openapi/v1.json`
- **THEN** the OpenAPI document has the title `Custom Title`

### Requirement: Configuration source precedence

The API host SHALL resolve configuration values with the following precedence (highest
first): `TEXTCHUNKER_*` environment variables, `appsettings.{Environment}.json`,
`appsettings.json`.

#### Scenario: Environment variables override appsettings.json

- **GIVEN** the environment variable `TEXTCHUNKER_APIDOCS__ENABLED=false` is set and
  `appsettings.json` contains `"ApiDocs": { "Enabled": true }`
- **WHEN** the API starts and a client requests `GET /scalar`
- **THEN** the API responds with `404 Not Found`
