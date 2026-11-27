using Microsoft.AspNetCore.Mvc;

using TextChunker.Api.Contracts;
using TextChunker.Chunking;

namespace TextChunker.Api.Endpoints;

public sealed class StrategiesEndpoint : IEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/strategies", () => Results.Ok(new StrategiesResponse(
            ChunkerFactory.SupportedStrategies)))
            .WithName("Strategies")
            .WithTags("Reference")
            .WithSummary("List of chunking strategies")
            .WithDescription("Allowed `strategy` values: `fixed`, `recursive`, `paragraph`, `semantic`.")
            .Produces<StrategiesResponse>(StatusCodes.Status200OK);

        return endpoints;
    }
}
