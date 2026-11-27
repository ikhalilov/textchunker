using System.Text;
using System.Threading.Channels;
using Microsoft.AspNetCore.Mvc;

using TextChunker.Abstractions;
using TextChunker.Api.Contracts;
using TextChunker.Api.Services;
using TextChunker.Writers;

namespace TextChunker.Api.Endpoints;

/// <summary>Streaming chunking: application/x-ndjson, one chunk per line.</summary>
public sealed class ChunkStreamEndpoint : IEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/chunk/stream", async (
            ChunkRequest request,
            ChunkingEngine engine,
            HttpContext http,
            ILogger<Program> logger) =>
        {
            try
            {
                ChunkSession session = engine.CreateSession(request);

                // Semantic runs in document mode: build the plan and chunks before sending headers,
                // so provider/limit errors are returned as 503/413 instead of an empty 200.
                if (session.Service.RequiresPreplanning)
                {
                    ChunkResult result = await engine.RunAsync(session, http.RequestAborted);
                    return Results.Stream(async output =>
                    {
                        var text = new StreamWriter(
                            output,
                            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                            4096,
                            leaveOpen: true)
                        {
                            AutoFlush = false,
                            NewLine = "\n"
                        };

                        foreach (Chunk chunk in result.Chunks)
                        {
                            await text.WriteLineAsync(
                                ChunkJson.Serialize(chunk).AsMemory(),
                                http.RequestAborted);
                        }
                        await text.FlushAsync(http.RequestAborted);
                    }, "application/x-ndjson; charset=utf-8");
                }

                return Results.Stream(async output =>
                {
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(http.RequestAborted);
                    CancellationToken token = cts.Token;

                    var channel = Channel.CreateBounded<Chunk>(new BoundedChannelOptions(64)
                    {
                        SingleReader = true,
                        SingleWriter = true,
                        FullMode = BoundedChannelFullMode.Wait
                    });

                    Task producer = Task.Run(() =>
                    {
                        try
                        {
                            session.Service.Process(
                                session.Source,
                                new ChannelChunkWriter(channel.Writer, token),
                                token);
                            channel.Writer.TryComplete();
                        }
                        catch (Exception exception)
                        {
                            // Propagate the error to the reader through the channel; otherwise the stream ends silently.
                            channel.Writer.TryComplete(exception);
                        }
                    }, CancellationToken.None);

                    var text = new StreamWriter(
                        output,
                        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                        4096,
                        leaveOpen: true)
                    {
                        AutoFlush = false,
                        NewLine = "\n"
                    };

                    try
                    {
                        await foreach (Chunk chunk in channel.Reader.ReadAllAsync(token))
                        {
                            await text.WriteLineAsync(ChunkJson.Serialize(chunk).AsMemory(), token);
                            await text.FlushAsync(token);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // The client disconnected — normal termination.
                    }
                    catch (Exception exception)
                    {
                        logger.LogError(exception, "Streaming response write error");
                    }
                    finally
                    {
                        cts.Cancel();

                        try
                        {
                            await producer;
                        }
                        catch (OperationCanceledException)
                        {
                        }
                        catch (Exception exception)
                        {
                            logger.LogError(exception, "Streaming chunking error");
                        }

                        try
                        {
                            await text.FlushAsync(CancellationToken.None);
                        }
                        catch (Exception)
                        {
                            // The response is already closed by the client.
                        }
                    }
                }, "application/x-ndjson; charset=utf-8");
            }
            catch (Exception exception)
            {
                return ApiErrors.ToResult(exception);
            }
        })
            .AddEndpointFilter<SemanticApiKeyFilter>()
            .WithName("ChunkStream")
            .WithTags("Chunking")
            .WithSummary("Streaming chunking (NDJSON)")
            .WithDescription(
                "Returns `application/x-ndjson`: one JSON chunk per line. " +
                "For `strategy=semantic`, chunks are built before the headers are sent, so provider " +
                "and limit errors arrive as 503/413 rather than a broken stream.")
            .Accepts<ChunkRequest>("application/json")
            .Produces<Chunk>(StatusCodes.Status200OK, "application/x-ndjson")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return endpoints;
    }
}
