using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using TextChunker.Api.Contracts;
using TextChunker.Api.Options;
using TextChunker.Api.Services;
using TextChunker.Tokenizers;

namespace TextChunker.Api.Endpoints;

/// <summary>File upload (.txt/.md/.markdown) as multipart/form-data.</summary>
public sealed class ChunkFileEndpoint : IEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/chunk/file", async (
            IFormFile? file,
            [FromForm] FileChunkForm? form,
            ChunkingEngine engine,
            IOptionsMonitor<ApiOptions> options,
            HttpContext http,
            ILogger<Program> logger) =>
        {
            FileChunkForm effectiveForm = form ?? new FileChunkForm();
            try
            {
                string text = await FileUploadReader.ReadAsync(
                    file,
                    effectiveForm.Encoding,
                    effectiveForm.InvalidEncoding,
                    options.CurrentValue.MaxTextChars,
                    http.RequestAborted);

                ChunkResult result = await engine.RunAsync(effectiveForm.ToRequest(text), http.RequestAborted);
                return Results.Ok(new ChunkResponse(result.Chunks, result.Stats));
            }
            catch (Exception exception)
            {
                if (exception is ArgumentException or PayloadTooLargeException or UnsupportedMediaTypeException or TokenizerLoadException or OperationCanceledException)
                {
                    logger.LogDebug(exception, "File upload validation error");
                }
                else
                {
                    logger.LogError(exception, "Unexpected file upload error");
                }

                return ApiErrors.ToResult(exception);
            }
        })
            .AddEndpointFilter<SemanticApiKeyFilter>()
            .DisableAntiforgery()
            .WithName("ChunkFile")
            .WithTags("Chunking")
            .WithSummary("Chunk an uploaded file")
            .WithDescription(
                "Accepts `multipart/form-data`: a `file` part (`.txt`, `.md`, `.markdown`) and chunking options " +
                "as form fields. For `semantic`, the flat fields `embedding*` and `semantic*` are available, " +
                "or the JSON strings `embedding` / `semantic`.")
            .Produces<ChunkResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return endpoints;
    }
}
