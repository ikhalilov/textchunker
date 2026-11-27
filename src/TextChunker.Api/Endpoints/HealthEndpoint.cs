using System.Reflection;
using Microsoft.AspNetCore.Mvc;

using TextChunker.Api.Contracts;

namespace TextChunker.Api.Endpoints;

public sealed class HealthEndpoint : IEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", () => Results.Ok(new HealthResponse(
            "ok",
            typeof(HealthEndpoint).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? "0.0.0")))
            .WithName("Health")
            .WithTags("Reference")
            .WithSummary("Service health")
            .WithDescription("Returns `ok` and the assembly version. Use it for health checks.")
            .Produces<HealthResponse>(StatusCodes.Status200OK);

        return endpoints;
    }
}
