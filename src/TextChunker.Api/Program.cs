using System.Text;

using TextChunker.Api.Extensions;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

const long MaxRequestBodySizeBytes = 20 * 1024 * 1024;

var builder = WebApplication.CreateBuilder(args);

// Configuration precedence: TEXTCHUNKER_* environment variables > appsettings.json.
// Note: the environment-variables prefix must include the trailing underscore (e.g.
// "TEXTCHUNKER_"), otherwise the source contributes no values in .NET 11.
builder.Configuration.AddEnvironmentVariables("TEXTCHUNKER_");

builder.Services.AddApiServices(builder.Configuration);

builder.WebHost.ConfigureKestrel(options =>
{
    // Request body limit; the text is additionally checked against MaxTextChars.
    options.Limits.MaxRequestBodySize = MaxRequestBodySizeBytes;
});

var app = builder.Build();

app.UseExceptionHandler();
app.MapApiDocs();

var api = app.MapGroup("/api/v1");

api.MapEndpoints();

app.Run();
