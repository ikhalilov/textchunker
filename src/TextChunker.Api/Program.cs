using System.Text;

using TextChunker.Api.Extensions;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

const long MaxRequestBodySizeBytes = 20 * 1024 * 1024;

var builder = WebApplication.CreateBuilder(args);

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
