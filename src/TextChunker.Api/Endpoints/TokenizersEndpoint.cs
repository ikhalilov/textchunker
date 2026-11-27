using Microsoft.AspNetCore.Mvc;

using TextChunker.Api.Contracts;
using TextChunker.Tokenizers;

namespace TextChunker.Api.Endpoints;

public sealed class TokenizersEndpoint : IEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/tokenizers", () => Results.Ok(new TokenizersResponse(
            TokenizerFactory.SupportedNames,
            HuggingFaceTokenizer.DefaultModelName)))
            .WithName("Tokenizers")
            .WithTags("Reference")
            .WithSummary("List of tokenizers")
            .WithDescription("Allowed `tokenizer` values and the default HuggingFace model.")
            .Produces<TokenizersResponse>(StatusCodes.Status200OK);

        return endpoints;
    }
}
