using Microsoft.AspNetCore.Mvc;

using TextChunker.Api.Contracts;
using TextChunker.Api.Services;

namespace TextChunker.Api.Endpoints;

/// <summary>Non-streaming chunking: the whole text is held in memory; the response contains all chunks + stats.</summary>
public sealed class ChunkEndpoint : IEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/chunk", async (ChunkRequest request, ChunkingEngine engine, HttpContext http) =>
        {
            try
            {
                ChunkResult result = await engine.RunAsync(request, http.RequestAborted);
                return Results.Ok(new ChunkResponse(result.Chunks, result.Stats));
            }
            catch (Exception exception)
            {
                return ApiErrors.ToResult(exception);
            }
        })
            .AddEndpointFilter<SemanticApiKeyFilter>()
            .WithName("Chunk")
            .WithTags("Chunking")
            .WithSummary("Chunk text into pieces")
            .WithDescription(
                "Splits `text` with the selected strategy and returns all chunks with aggregated statistics. " +
                "For `strategy=semantic`, an available embedding server (llama.cpp) or `provider=hash` is required.")
            .Accepts<ChunkRequest>("application/json")
            .Produces<ChunkResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return endpoints;
    }
}
